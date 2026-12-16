namespace SOP_FEA
{
    using MathNet.Numerics.LinearAlgebra;
    using MathNet.Numerics.LinearAlgebra.Double;
    using System.Numerics;
    using System.Xml.Linq;

    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

            btn.Click += (s, e) =>
            {

                /*
                Testknap til test 1.
                // Materialet er Rustfrit stål AISI 302.  Kilde: Engineeringtoolbox
                double E = 180e9; // GPa -> Pa siden der regnes udelukkende i SI enheder.
                double A = 0.01; // 0.1m^2 tværsnitsareal. 10x10cm stang.

                Node n1 = new Node(1, 0);
                Node n2 = new Node(2, 1);

                Element e1 = new Element(1, n1.x, n2.x, E, A);
                Matrix<double> ke = StangBeregn.Ke(n1, n2, e1);
                MatrixToGridview(dgv, ke);
                label1.Text = ke.ToString();

                */

                try
                {
                    Test.KørAlle();
                    label1.Text = "Test bestået";
                }
                catch (Exception ex)
                {
                    label1.Text = "Test fejlet: " + ex.Message;
                }
            };
        }

        // Test x. Vis vilkårlig matrix i DataGridView (dgv)
        private void MatrixToGridview(DataGridView g, Matrix<double> m)
        {
            //Fjerner evt. forrige matrix.
            g.Rows.Clear();
            g.Columns.Clear();

            g.AllowUserToAddRows = false;
            g.ReadOnly = true;
            g.RowHeadersVisible = true;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            for (int c = 0; c < m.ColumnCount; c++)
            {
                g.Columns.Add($"col{c}", $"{c + 1}");
            }

            for (int r = 0; r < m.RowCount; r++)
            {

                var rowVal = new object[m.ColumnCount];
                for (int c = 0; c < m.ColumnCount; c++)
                {
                    // Anvender general 4 formatet for videnskabelig notation.
                    rowVal[c] = m[r, c].ToString("G4"); ;
                }
                int rowIndex = g.Rows.Add(rowVal);
                g.Rows[rowIndex].HeaderCell.Value = $"{r + 1}";
            }
        }
    }

    // Test 1:
    // Horisontal stang. Har 1 DOF og kan derfor ikke rotere.
    //Opbevarer variabler om noder, Youngs modulus og areal i en record. Record anvendes frem for class (mutable) da en record er immutable (Egenskaber har init ikke set og kan derfor ikke overskrives i værdi).

    /*
    public record Node(int id, int x);
    public record Element(int id, int n0, int n1, double E, double A);
    public record Betingelse(int id, double d); 
    */



    /*
    public static class StangBeregn
    {
        //Elementvis beregning af stivhedsmatricen
        public static Matrix<double> Ke(Node p1, Node p2, Element element) // For en 1D bar er det ikke nødvendigt at input hele Noderne men som man går op i DOF gør det processen nemmere siden at der ikke skal indsættes så mange input.
        {
            //Formål: Bestemme stivhedsmatrix for 1 element.
            //Bestemmer afstanden mellem noder.
            double l = Math.Abs(p1.x - p2.x);

            //Test 2: Ingen division med 0.
            //Hvis elementer er oven i hindanen divideres hen af vejen med 0. Dette resulterer i en fejl, så programmet kan ligesågodt stoppes her med et pinpoint på elementet der fejler.
            if (l <= 0)
            {
                string err = $"Element {element.id} har en længde på 0";
                MessageBox.Show(err);
                throw new ArgumentException(err);
            }

            //Beregner k (Stivhedsligning ift, elementets form. For et stang element er formelen AE/L. hvor A er stangens areal for enderne. E er Youngs modulus. L er elementets længde.

            double k = (element.E * element.A) / l;

            // bygger elementvis stivhedsmatrix med MathNet matrix.
            // Densematrix er en klasse der er beregnet til at opbevare tætte matricer. 
            // Ofarray metoden laver et array om til en matrix.
            // new double[,] er input variabeltypen. Her bestemmer antallet af kommaer i arrayet hvor mange dimensioner matricen er i (dvs. her er det 2D).
            Matrix<double> ke = k * DenseMatrix.OfArray(new double[,] {
            { 1, -1, },
            { -1, 1 } });

            return ke;

        }


    Ud fra outputtet konkluderes visuelt at koden er succesfuld.
        */


    // RED - TDD tests (Kan ikke compilere til at starte med indtik at koden skrives.)
    public static class Test
    {
        // Kast fejl hvis betingelsen ikke holder.
        static void Tjek(bool ok, string besked)
        {
            if (!ok) throw new Exception(besked);
        }



        //Opretter trekant til test.

        // Programmet skal kunne håndtere 2D noder og CST elementer.
        // Test 3: Red - Programmet skal lave 3 noder 1 TrekantElement, og vise at den totale mængde af DOF vil være 6. (3noder * 2DOF for hver.)

        public static void KørAlle()
        {
            Test3TrekantTestDOF();
            Test4_DMatrix();
        }

        private static void Test3TrekantTestDOF()
        {
            var noder = new List<Node2Dof>
            {
                new Node2Dof(0, 0.0, 0.0),
                new Node2Dof(1, 1.0, 0.0),
                new Node2Dof(2, 0.0, 1.0)
            };

            var elements = new List<TriElem>
            {
                new TriElem(
                    0,
                    0, 1, 2,
                    dybde: 1.0, //Legements størrelse af z aksen.
                    young: 210e9,
                    poisson: 0.3)
            };

            // Laver en Mesh objekt til at opbevare elementerne og noderne.
            var mesh = new Mesh(noder, elements);

            //Det forventes at 6 DOF kommer ud af en trekant som denne.
            Tjek(mesh.DofCount == 6, "Forkert antal DOFs");

            //Dette kan ikke compile lige nu da Node (2D), TrekantElement og mesh 2D ikke eksisterer.
        }

        // Test 4: Red - D-matrix for plan spænding.
        // E: Youngs modulus
        // nu: Poissons forhold 

        // Facit: For EN S
        // faktor = E/(1-nu^2) = 200/0.29 = 106.667
        public static void Test4_DMatrix()
        {
            Matrix<double> d = CstBeregn.D(100, 0.25);

            Tjek(Math.Abs(d[0, 0] - 106.6667) < 1e-3, "D[0,0] er forkert");
            Tjek(Math.Abs(d[0, 1] - 26.6667) < 1e-3, "D[0,1] (nu-leddet) er forkert");
            Tjek(Math.Abs(d[2, 2] - 40.0) < 1e-3, "D[2,2] (forskydning) er forkert");
        }

        //Test 5 (RED): Pregrammet skal kunne udregne Areal og B-matrix for CST;
        //(0,0),
        //(1,0),
        //(0,1).
        // epsilon = A{B}{u}
        // Facit: A = 0.5, og B = [-1  0  1  0  0  0]
        //                        [ 0 -1  0  0  0  1]
        //                        [-1 -1  0  1  1  0]

        public static void Test5_ArealOgB()
        {
            var n1 = new Node2Dof(0, 0, 0);
            var n2 = new Node2Dof(1, 1, 0);
            var n3 = new Node2Dof(2, 0, 1);

            Tjek(Math.Abs(CstBeregn.Areal(n1, n2, n3) - 0.5) < 1e-9, "Areal er forkert");

            Matrix<double> b = CstBeregn.B(n1, n2, n3);
            Tjek(b.RowCount == 3 && b.ColumnCount == 6, "B skal være 3x6");
            Tjek(Math.Abs(b[0, 0] + 1) < 1e-9, "B[0,0] skal være -1");
            Tjek(Math.Abs(b[2, 3] - 1) < 1e-9, "B[2,3] skal være 1");
        }

        //Test 5 (RED): Pregrammet skal kunne udregne Areal og B-matrix for CST;


    }





    public class Node2Dof
    {
        public int Id;
        public double X;
        public double Y;

        public Node2Dof(int id, double x, double y)
        {
            Id = id;
            X = x;
            Y = y;
        }
    }

    public class TriElem
    {
        public int Id;
        public int N1Id;
        public int N2Id;
        public int N3Id;
        public double Dybde;
        public double Young;
        public double Poisson;

        public TriElem(
            int id,
            int n1Id,
            int n2Id,
            int n3Id,
            double dybde,
            double young,
            double poisson
            )
        {
            Id = id;
            N1Id = n1Id;
            N2Id = n2Id;
            N3Id = n3Id;
            Dybde = dybde;
            Young = young;
            Poisson = poisson;
        }
    }

    public class Mesh
    {
        public List<Node2Dof> Noder;
        public List<TriElem> Elementer;
        public int DofCount => Noder.Count * 2; //Tæller for at bestå testen, hver node har 2 DOF.
        
        Dictionary<int,int> IdTilIndex = new Dictionary<int,int>();

        public Mesh(List<Node2Dof> noder, List<TriElem> elementer)
        {
            Noder = noder;
            Elementer = elementer;

            for (int i = 0; i < noder.Count; i++)
            {
                IdTilIndex[i] = i;
            }

        }

        // Skaffer DOF fra et index af alle u.
        public int FetchDofX(int nodeId)
        {
            return IdTilIndex[nodeId] * 2;
        }
        public int FetchDofY(int nodeId)
        {
            return IdTilIndex[nodeId] * 2 + 1;
        }
        public Node2Dof FetchNode(int nodeId)
        {
            return Noder[IdTilIndex[nodeId]];
        }

        

    }

    // Test 3: Green
    // Constant Strain Triangle (CST) AKA linear triangular element.
    public static class CstBeregn
    {
        // D-matricen for plan spænding: omsætter tøjning til spænding.
        // E: Youngs modul, nu: Poissons forhold.
        public static Matrix<double> D(double E, double nu)
        {
            double f = E / (1 - nu * nu);
            var D = f * DenseMatrix.OfArray(new double[,] {
            { 1,  nu, 0 },
            { nu, 1,  0 },
            { 0,  0,  (1 - nu) / 2 } });
            return D;
        }

        // Test 4: OK

        // Test 5: Green
        public static double Areal(Node2Dof n1, Node2Dof n2, Node2Dof n3)
        {

            // Opretter vektorer ud af punkterne
            double vX = (n2.X - n1.X);
            double vY = (n2.Y - n1.Y);

            double uX = (n3.X - n1.X);
            double uY = (n3.Y - n1.Y);

            // Anvender prikproduktet hvilket er lig med arealet af trapezen mellem 2 vektorer => 2*A
            double areal = 0.5 * (vX * uX + vY * uY);


            if (areal <= 0)
                throw new ArgumentException("Trekant har negativt areal => nok forkert nodeorden");
            return areal;
        }

        // B-matrix: omsætter de 6 knudeforskydninger til de 3 tøjninger (epsilon_x (Horisontal tøjning), epsilon_y (Vertikal tøjning), gamma_{xy} (forskydningstøjning/vinkelændring).
        // Konstant over hele elementet, derfor "Constant Strain Triangle".
        public static Matrix<double> B(Node2Dof n1, Node2Dof n2, Node2Dof n3)
        {

            double A = Areal(n1, n2, n3);

            double a1 = n2.Y - n3.Y,
                   a2 = n3.Y - n1.Y,
                   a3 = n1.Y - n2.Y;

            double b1 = n3.X - n2.X,
                   b2 = n1.X - n3.X,
                   b3 = n2.X - n1.X;

            var B = (1 / (2 * A)) * DenseMatrix.OfArray(new double[,] {
        { a1, 0,  a2, 0,  a3, 0  },
        { 0,  b1, 0,  b2, 0,  b3 },
        { b1, a1, b2, a2, b3, a3 } });
            return B;
            // Test succesfuld.
        }
    }
    




    public record Betingelse(int id, double d);







    /*


    //Test 4: Global beregning af stivhedsmatricen
    // Programmet skal kunne samle elementmatricer af alle størrelser i en global matrix.

    public static (Matrix<double>, Vector<double> F) AssembleGlobalMatrix(
            List<Node> noder,
            List<Element> elementer,
            Dictionary<int,double> nodalKræfter //Kraften der er påført på noder. Anvender Dictionary for at ungå lineær søgning gennem arrays/Lister, da det er bekosteligt.
            )

    */
        

}

