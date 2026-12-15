namespace SOP_FEA
{
    using MathNet.Numerics.LinearAlgebra;
    using MathNet.Numerics.LinearAlgebra.Double;

    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

            btn.Click += (s, e) =>
            {
                // Materialet er Rustfrit stål AISI 302.  Kilde: Engineeringtoolbox
                double E = 180e9; // GPa -> Pa siden der regnes udelukkende i SI enheder.
                double A = 0.01; // 0.1m^2 tværsnitsareal. 10x10cm stang.

                Node n1 = new Node(1, 0);
                Node n2 = new Node(2, 1);

                Element e1 = new Element(1, n1.x, n2.x, E, A);
                Matrix<double> ke = StangBeregn.Ke(n1, n2, e1);
                MatrixToGridview(dgv, ke);
                label1.Text = ke.ToString();
            };
        }

        // Test 3. Vis vilkårlig matrix i DataGridView (dgv)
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
    public record Node(int id, int x);
    public record Element(int id, int n0, int n1, double E, double A);

    public record Betingelse(int id, double d);

    public static class StangBeregn
    {
        //Elementvis beregning af stivhedsmatricen
        public static Matrix<double> Ke(Node p1, Node p2, Element element) // For en 1D bar er det ikke nødvendigt at input hele Noderne men som man går op i DOF gør det processen nemmere siden at der ikke skal indsættes så mange input.
        {
            //Formål: Bestemme stivhedsmatrix for 1 element.
            //Bestemmer afstanden mellem noder.
            double l = Math.Abs(p1.x - p2.x);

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
        //Test 2: Global beregning af stivhedsmatricen

        

    }



}
