namespace SOP_FEA
{
    using MathNet.Numerics;
    using MathNet.Numerics.LinearAlgebra;
    using MathNet.Numerics.LinearAlgebra.Double;
    using System.Xml.Linq;
    using static MathNet.Numerics.Precision;
    using static System.Windows.Forms.VisualStyles.VisualStyleElement.Rebar;

    public partial class Form1 : Form
    {
        private Button btnTest = new Button();
        private Button btnSim = new Button();
        private Button btnKonv = new Button();
        private Label label1 = new Label();
        private TextBox txtAmp = new TextBox();
        private Label lblAmp = new Label();
        private DataGridView dgv = new DataGridView();
        private Panel pnl = new Panel();
        private Simulering? sim;   // Seneste simulering, null før første tryk på Simuler forsøg.

        public Form1()
        {
            InitializeComponent();

            btnTest.Text = "Kør tests";
            btnTest.Location = new Point(25, 25);
            btnTest.Size = new Size(150, 25);
            btnTest.Click += (s, e) =>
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

                Test.Test_alle();
                label1.Text = "Alle tests bestået";
            };

            // Simulerer forsøget med 20 kg og sammenligner med målingerne.
            btnSim.Text = "Simuler forsøg";
            btnSim.Location = new Point(25, 50);
            btnSim.Size = new Size(150, 25);
            btnSim.Click += (s, e) =>
            {
                int nt = 6; // Elementer gennem tykkelsen. 8 tager lidt tid, 12 er for tungt med tætte matricer.
                Cursor = Cursors.WaitCursor;
                label1.Text = "Beregner...";
                label1.Refresh();

                sim = Forsøg.Beregn(nt);
                TabelTilGridview(dgv, Forsøg.Kolonner, Forsøg.Rækker(sim));
                label1.Text = $"{sim.Mesh.Noder.Count} noder, {sim.Mesh.Elementer.Count} CST";
                pnl.Invalidate();
                Cursor = Cursors.Default;
            };

            // Konverger: samme forsøg ved forskellig finhed af nettet.
            btnKonv.Text = "Konverger";
            btnKonv.Location = new Point(25, 75);
            btnKonv.Size = new Size(150, 25);
            btnKonv.Click += (s, e) =>
            {
                Cursor = Cursors.WaitCursor;
                double F = 20 * Forsøg.g; // 20 kg
                string[] kolonner = { "nt", "noder", "antal CST", "uy [mm]" };
                var rækker = new List<string[]>();

                foreach (int nt in new int[] { 2, 4, 6, 8 })
                {
                    label1.Text = $"nt = {nt} ...";
                    label1.Refresh();

                    Simulering r = Forsøg.Beregn(nt);
                    rækker.Add(new string[] { nt.ToString(), r.Mesh.Noder.Count.ToString(), r.Mesh.Elementer.Count.ToString(), r.Uy(F).ToString("G4") });

                    // Tabellen opdateres undervejs.
                    TabelTilGridview(dgv, kolonner, rækker);
                    dgv.Refresh();
                }
                label1.Text = "Konverger færdig";
                Cursor = Cursors.Default;
            };

            // Forstørrelse af deformationen i tegningen.
            txtAmp.Text = "10";
            txtAmp.Location = new Point(25, 100);
            txtAmp.Size = new Size(60, 25);
            txtAmp.TextChanged += (s, e) => pnl.Invalidate();
            lblAmp.Text = "Forstørrelse";
            lblAmp.Location = new Point(90, 103);
            lblAmp.AutoSize = true;

            // Tegneflade: nettet farvet efter von Mises ved 20 kg.
            pnl.Location = new Point(625, 25);
            pnl.Size = new Size(550, 450);
            pnl.BackColor = Color.White;
            pnl.Paint += (s, e) =>
            {
                if (sim == null) return;
                double F = 20 * Forsøg.g;
                // Forskydningerne er under 1 mm, så de forstørres.
                if (!double.TryParse(txtAmp.Text, out double amp)) amp = 1.0;
                CstBeregn.TegnMesh(e.Graphics, sim.Mesh, sim.U1 * F, amp, Test.S250GD.sigY, pnl.ClientSize);
            };

            dgv.Location = new Point(200, 25);
            dgv.Size = new Size(400, 250);

            label1.Location = new Point(25, 135);
            label1.AutoSize = true;

            Controls.Add(btnTest);
            Controls.Add(btnSim);
            Controls.Add(btnKonv);
            Controls.Add(txtAmp);
            Controls.Add(lblAmp);
            Controls.Add(label1);
            Controls.Add(dgv);
            Controls.Add(pnl);
        }

        // Viser en tabel i DataGridView (dgv). Samme som MatrixToGridview, men med tekst i stedet for Matrix.
        private void TabelTilGridview(DataGridView g, string[] kolonner, List<string[]> rækker)
        {
            //Fjerner evt. forrige tabel.
            g.Rows.Clear();
            g.Columns.Clear();

            g.AllowUserToAddRows = false;
            g.ReadOnly = true;
            g.RowHeadersVisible = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            for (int c = 0; c < kolonner.Length; c++)
            {
                g.Columns.Add($"col{c}", kolonner[c]);
            }

            for (int r = 0; r < rækker.Count; r++)
            {
                g.Rows.Add(rækker[r]);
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

           Ud fra outputtet konkluderes visuelt at koden er succesfuld. (Manuel TDD test, siden at der alligevel kun laves 2 itterationer med stang elementet, før det kommenteres ud)
        */


    // Materiale: opbevarer materialeparametre i SI-enheder (Pa, ikke GPa/MPa).
    // Record anvendes (som til Node og Element) da værdierne ikke skal kunne ændres efter oprettelse.
    // Materiale klassen (record) er modelleret efter kilden: https://www.mfgrobots.com/Article/material/metal/38590.html
    public record Materiale(
        string navn,    //Fulde navn
        double E,       // Youngs modul (elastisk modul) [Pa]
        double nu,      // Poissons forhold 
        double G,       // Forskydningsmodul [Pa]
        double sigU,    // Brudstyrke / trækstyrke [Pa]
        double sigY,    // Flydespænding Rp0.2 [Pa]
        double shear      // Brudforlængelse
    );

    public static class Test
    {
        // Kast fejl hvis betingelsen ikke holder.
        static void Tjek(bool ok, string besked)
        {
            if (!ok) throw new Exception(besked);
        }

        // S250GD (lavkulstål). Kilde: https://www.mfgrobots.com/Article/material/metal/38590.html
        // Youngs modul er opgivet som 200-215 GPa. Der vælges 200 GPa.
        public static Materiale S250GD = new Materiale(
            navn: "EN 10326 S250GD Cold Rolled Structural Steel – High-Grade, Low Carbon Steel",
            E: 200e9,
            nu: 0.29,
            G: 82e9,
            sigU: 330e6,
            sigY: 250e6,
            shear: 0.19
        );

        //Opretter trekant til test.
        // Programmet skal kunne håndtere 2D noder og CST elementer.
        // Test 3: Red - Programmet skal lave 3 noder 1 TrekantElement, og vise at den totale mængde af DOF vil være 6. (3noder * 2DOF for hver.)

        public static void Test_alle()
        {
            Test3TrekantTestDOF();
            Test4_DMatrix();
            Test5_ArealOgB();
            Test6_KeCST();
            Test7_GlobalStiffness();
            Test8_Træk();
            Test9_Spænding();
            Test10_Farve();
            Test11_Linjer();
            Test12_Vinkelbeslag();
            Test13_Last();
            Test14_Ligevægt();

        }

        private static void Test3TrekantTestDOF()
        {
            var noder = new List<Node2Dof>
            {
                new Node2Dof(0, 0.0, 0.0),
                new Node2Dof(1, 1.0, 0.0),
                new Node2Dof(2, 0.0, 1.0)
            };

            var elements = new List<CST>
            {
                new CST(
                    0,
                    0, 1, 2,
                    dybde: 1.0, //Legements størrelse af z aksen.
                    E: S250GD.E,
                    nu: S250GD.nu
                )

            };

            // Laver en Mesh objekt til at opbevare elementerne og noderne.
            var mesh = new Mesh(noder, elements);

            //Det forventes at 6 DOF kommer ud af en trekant som denne.
            Tjek(mesh.DofCount == 6, "Forkert antal DOFs");

            //Dette kan ikke compile lige nu da Node (2D), TrekantElement og mesh 2D ikke eksisterer.
        }

        // Test 4: Red - D-matrix for plan spænding.

        public static void Test4_DMatrix()
        {
            Matrix<double> d = CstBeregn.D(200, 0.29);

            Matrix<double> forventet = DenseMatrix.OfArray(new double[,]
{
            { 218.3645,  63.3257,  0.0     },
            {  63.3257, 218.3645,  0.0     },
            {   0.0,      0.0,     77.5194  }
});

            Tjek(Precision.AlmostEqual(d, forventet, 1e-2), $"Test 4: D er forkert; Forventet {forventet}, Aktuel {d}");
        }

        //Test 5 (RED): Programmet skal kunne udregne Areal og B-matrix for CST;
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

            Tjek(Math.Abs(CstBeregn.Areal(n1, n2, n3) - 0.5) < 1e-9, $"Test 5: Areal er forkert {Math.Abs(CstBeregn.Areal(n1, n2, n3) - 0.5)} !< 1e-9");

            Matrix<double> b = CstBeregn.B(n1, n2, n3);
            Tjek(b.RowCount == 3 && b.ColumnCount == 6, $"Test 5: B skal være 3x6; {b.RowCount}x{b.ColumnCount}");
            Tjek(Math.Abs(b[0, 0] + 1) < 1e-9, $"Test 5: B[0,0] skal være -1; {Math.Abs(b[0, 0] + 1)} ");
            Tjek(Math.Abs(b[2, 3] - 1) < 1e-9, $"Test 5: B[2,3] skal være 1 {Math.Abs(b[2, 3] - 1)}");
        }

        //Test 5 (RED): Pregrammet skal kunne udregne Areal og B-matrix for CST;

        // Test 6 Red: Programmet skal kunne opratte stivhedsmatricen for elementet.

        public static void Test6_KeCST()
        {
            var n1 = new Node2Dof(0, 0, 0);
            var n2 = new Node2Dof(1, 1, 0);
            var n3 = new Node2Dof(2, 0, 1);
            var cst = new CST(0, 0, 1, 2, 1.0, 1.0, 0.0);

            Matrix<double> ke = CstBeregn.Ke(n1, n2, n3, cst);

            // Formel er 1/(2A)[K_e]
            Tjek(ke.RowCount == 6 && ke.ColumnCount == 6, $"Test 6: Ke skal være 6x6; {ke}");
            Tjek(Math.Abs(ke[0, 0] - 0.75) < 1e-9, $"Test 6: Ke[0,0] skal være 0.75, {ke}");
            Tjek(Math.Abs(ke[2, 2] - 0.5) < 1e-9, $"Test 6: Ke[2,2] skal være 0.5, {ke}");

            // Test 6b: Dybden indgår i Ke. Dybde 2 giver Ke[0,0] = 1.5.
            var cst2 = new CST(0, 0, 1, 2, 2.0, 1.0, 0.0);
            Matrix<double> ke2 = CstBeregn.Ke(n1, n2, n3, cst2);
            Tjek(Math.Abs(ke2[0, 0] - 1.5) < 1e-9, $"Test 6b: Ke[0,0] skal være 1.5, {ke2[0, 0]}");

            // Stivlegemetest: flyttes alle noder 1 i x, må der ikke opstå kræfter.
            var u = DenseVector.OfArray(new double[] { 1, 0, 1, 0, 1, 0 });
            Tjek((ke * u).L2Norm() < 1e-9, "Test 6: Stivlegemebevægelse giver kræfter");

        }

        // Testlegemet til test 7-9: to CST sat sammen til et kvadrat (figur 4 i rapporten)
        //  3 ------- 2
        //  |  T2   / |
        //  |     /   |
        //  |   /  T1 |
        //  0 ------- 1
        private static Mesh Kvadrat(double E, double nu, double dybde)
        {
            var noder = new List<Node2Dof>
            {
            new Node2Dof(0, 0, 0),
            new Node2Dof(1, 1, 0),
            new Node2Dof(2, 1, 1),
            new Node2Dof(3, 0, 1)
            };
            var elementer = new List<CST>
            {
            new CST(0, 0, 1, 2, dybde, E, nu),
            new CST(1, 0, 2, 3, dybde, E, nu)};
            return new Mesh(noder, elementer);
        }

        //Test 7 red: Programmet skal kunne samle elementmatricerne i en 8x8 matrix.

        public static void Test7_GlobalStiffness()
        {
            Mesh mesh = Kvadrat(1, 0, 1);
            Matrix<double> K = CstBeregn.Global(mesh);

            Tjek(K.ColumnCount == 8 && K.RowCount == 8, $"Test 7: K skal være 8x8; {K.RowCount}x{K.ColumnCount}");
            Tjek(Math.Abs(K[0, 0] - 0.75) < 1e-9, $"Test 7: K[0,0] skal være 0.75, {K[0, 0]}");
            Tjek(K.IsSymmetric(), "Test 7: K skal være symmetrisk"); // Chekker ikke RowCount og ColumnCount kun index.

            // Tjekker for fejl i meshberegning ved at rykke kvadratet og beregne længden af kraftvektoren' (L2, er vektorlængde af hvilkårlig dimension, mens L bare er euklidisk)
            var u = DenseVector.OfArray(new double[] { 1, 1, 1, 1, 1, 1, 1, 1 });
            Tjek((K * u).L2Norm() < 1e-9, "Test 7: Stivlegemebevægelse giver kræfter");
        }

        // Test 8 red
        // En plade fastgjort på venstre side og trukket fra højre.

        public static void Test8_Træk()
        {
            Mesh mesh = Kvadrat(1.0, 0.3, 1.0);
            Matrix<double> K = CstBeregn.Global(mesh);

            // Kraft 1 i x fordelt på de to noder på højre kant (node 1 og 2).
            var F = Vector<double>.Build.Dense(mesh.DofCount);
            F[mesh.FetchDofX(1)] = 0.5;
            F[mesh.FetchDofX(2)] = 0.5;

            // Randbetingelser: DOF-nummer -> påtvunget forskydning.
            var rb_dict = new Dictionary<int, double>
            {
                // node 0 er fastgjort i x og y (trekant-betingelse)
                { mesh.FetchDofX(0), 0.0 },
                { mesh.FetchDofY(0), 0.0 },
                // node 0 er fastgjort i x og y (trekant med hjul - betingelse)
                { mesh.FetchDofX(3), 0.0 }
            };

            Vector<double> u = CstBeregn.Løs(K, F, rb_dict);

            Tjek(Math.Abs(u[mesh.FetchDofX(1)] - 1.0) < 1e-9, $"Test 8: ux node 1 skal være 1, {u[mesh.FetchDofX(1)]}");
            Tjek(Math.Abs(u[mesh.FetchDofX(2)] - 1.0) < 1e-9, $"Test 8: ux node 2 skal være 1, {u[mesh.FetchDofX(2)]}");
            Tjek(Math.Abs(u[mesh.FetchDofY(2)] + 0.3) < 1e-9, $"Test 8: uy node 2 skal være -0.3, {u[mesh.FetchDofY(2)]}");

            // Printede F = Ku i en MessageBox. Fjernet, så matricen ikke vises ved hver test.
        }

        // Test 9 Red: Spænding i hvert element ved brug af von Mises.
        // Forskydninger fra test 8 anvendes: ux = x, uy = -0.3*y => eps = [1, -0.3, 0] => sigma = [1, 0, 0]
        public static void Test9_Spænding()
        {
            Mesh mesh = Kvadrat(1.0, 0.3, 1.0);
            // u[4] er ca. 2e-19 hvilket er approx 0.
            Vector<double> u = DenseVector.OfArray(new double[] { 0, 0, 1, 0, 1, -0.3, 0, -0.3 });

            foreach (CST cst in mesh.Elementer)
            {
                Vector<double> sig = CstBeregn.Spænding(mesh, cst, u);
                Tjek(Math.Abs(sig[0] - 1.0) < 1e-9, $"Test 9: sigma_x skal være 1, {sig[0]}");
                Tjek(Math.Abs(sig[1]) < 1e-9, $"Test 9: sigma_y skal være 0, {sig[1]}");
                Tjek(Math.Abs(sig[2]) < 1e-9, $"Test 9: tau_xy skal være 0, {sig[2]}");
                Tjek(Math.Abs(CstBeregn.VonMises(sig) - 1.0) < 1e-9, $"Test 9: von Mises skal være 1; Aktuel = {CstBeregn.VonMises(sig)}");
            }
        }

        // Test 10 Red: Farveskala: 0 = blå, 1 = rød.
        public static void Test10_Farve()
        {
            Color lav = CstBeregn.Spektrum(0.0);
            Color max = CstBeregn.Spektrum(1.0);
            Tjek(lav.R == 0 && lav.G == 0 && lav.B == 255, $"Test 10: 0 skal være blå, {lav}");
            Tjek(max.R == 255 && max.G == 0 && max.B == 0, $"Test 10: 1 skal være rød, {max}");
        }

        // Test 11 Red: Gitterlinjer. {0, 3, 10} med antal {2, 7} => 0, 1.5, 3, 4, ..., 10 (10 punkter).
        public static void Test11_Linjer()
        {
            double[] l = CstBeregn.Linjer(new double[] { 0, 3, 10 }, new int[] { 2, 7 });
            Tjek(l.Length == 10, $"Test 11: skal have 10 punkter, {l.Length}");
            Tjek(Math.Abs(l[1] - 1.5) < 1e-12, $"Test 11: l[1] skal være 1.5, {l[1]}");
            Tjek(Math.Abs(l[2] - 3.0) < 1e-12, $"Test 11: l[2] skal være 3, {l[2]}");
            Tjek(Math.Abs(l[9] - 10.0) < 1e-12, $"Test 11: l[9] skal være 10, {l[9]}");
        }

        // Test 12 Red: Arealet er uafhængigt af nettet. Håndregnet: 3*70 + 67*3 = 411 mm^2 = 4.11e-4 m^2
        public static void Test12_Vinkelbeslag()
        {
            foreach (int nt in new int[] { 2, 4, 8 })
            {
                Mesh m = CstBeregn.Vinkelbeslag(nt, 47.5, 23.0, 0.055, S250GD.E, S250GD.nu);
                double sum = 0;
                foreach (CST c in m.Elementer)
                    sum += CstBeregn.Areal(m.FetchNode(c.N1Id), m.FetchNode(c.N2Id), m.FetchNode(c.N3Id));
                Tjek(Math.Abs(sum - 4.11e-4) < 1e-10, $"Test 12: nt = {nt}, samlet areal skal være 4.11e-4, {sum}");
            }
        }

        // Test 13 Red: Lasten fordeles under klemmen. Summen er F nedad og 0 i x.
        public static void Test13_Last()
        {
            Mesh m = CstBeregn.Vinkelbeslag(4, 47.5, 23.0, 0.055, S250GD.E, S250GD.nu);
            Vector<double> f = CstBeregn.Last(m, 100.0, 47.5, 23.0);

            double sumX = 0, sumY = 0;
            foreach (Node2Dof n in m.Noder)
            {
                sumX += f[m.FetchDofX(n.Id)];
                sumY += f[m.FetchDofY(n.Id)];

                // Ingen last uden for klemmen (36 mm - 59 mm).
                if (n.X < 0.036 - 1e-9 || n.X > 0.059 + 1e-9)
                    Tjek(f[m.FetchDofY(n.Id)] == 0.0, $"Test 13: node {n.Id} uden for klemmen har last");
            }
            Tjek(Math.Abs(sumX) < 1e-9, $"Test 13: sum i x skal være 0, {sumX}");
            Tjek(Math.Abs(sumY + 100.0) < 1e-9, $"Test 13: sum i y skal være -100, {sumY}");
        }

        // Test 14 Red: Ligevægt. 1 N nedad => reaktionerne giver 1 N opad i y og 0 i x.
        public static void Test14_Ligevægt()
        {
            Mesh m = CstBeregn.Vinkelbeslag(2, 47.5, 23.0, 0.055, S250GD.E, S250GD.nu);
            Matrix<double> K = CstBeregn.Global(m);
            Vector<double> F = CstBeregn.Last(m, 1.0, 47.5, 23.0);
            Dictionary<int, double> rb_dict = CstBeregn.Indspænding(m, 0.050);

            Vector<double> u = CstBeregn.Løs(K, F, rb_dict);

            // R = K*u - F er kun forskellig fra 0 i de fastholdte DOF.
            Vector<double> R = K * u - F;
            double sumRx = 0, sumRy = 0;
            foreach (Node2Dof n in m.Noder)
            {
                if (rb_dict.ContainsKey(m.FetchDofX(n.Id)))
                {
                    sumRx += R[m.FetchDofX(n.Id)];
                    sumRy += R[m.FetchDofY(n.Id)];
                }
            }
            Tjek(Math.Abs(sumRx) < 1e-6, $"Test 14: sum af reaktioner i x skal være 0, {sumRx}");
            Tjek(Math.Abs(sumRy - 1.0) < 1e-6, $"Test 14: sum af reaktioner i y skal være 1, {sumRy}");
        }

    }

    // Test 3 Green
    // Implementerer noder med 2 DOF; x og y.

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

    // Test 3 Green
    // Implementer trekant med konstant tøjning; Constant Strain Triangle (CST). Udvikler sig lineært.

    public class CST
    {
        public int Id;
        public int N1Id;
        public int N2Id;
        public int N3Id;
        public double Dybde;
        public double E;
        public double nu;

        public CST(
            int id,
            int n1Id,
            int n2Id,
            int n3Id,
            double dybde,
            double E,
            double nu
            )
        {
            Id = id;
            N1Id = n1Id;
            N2Id = n2Id;
            N3Id = n3Id;
            Dybde = dybde;
            this.E = E;
            this.nu = nu;
        }
    }

    public class Mesh
    {
        public List<Node2Dof> Noder;
        public List<CST> Elementer;
        public int DofCount => Noder.Count * 2; //Tæller for at bestå testen, hver node har 2 DOF.

        Dictionary<int, int> IdTilIndex = new Dictionary<int, int>();

        public Mesh(List<Node2Dof> noder, List<CST> elementer)
        {
            Noder = noder;
            Elementer = elementer;

            for (int i = 0; i < noder.Count; i++)
            {
                IdTilIndex[noder[i].Id] = i;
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
            double areal = 0.5 * (vX * uY - vY * uX);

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
            { a1, 0, a2, 0, a3, 0 },
            { 0, b1, 0, b2, 0, b3 },
            { b1, a1, b2, a2, b3, a3 } 
            });
            return B;
            // Test succesfuld.
        }
    
    
        // Test 6 green

        // Elementets stivhedsmatrix: Ke = t * A * B^T * D * B
        // B er konstant da elementet er en CST, så integralet over elementet er tykkelse * areal
        public static Matrix<double> Ke(Node2Dof n1, Node2Dof n2, Node2Dof n3, CST cst)
        {
            double A = Areal(n1, n2, n3);
            Matrix<double> B = CstBeregn.B(n1, n2, n3);
            Matrix<double> D = CstBeregn.D(cst.E, cst.nu);

            var Ke = cst.Dybde * A * B.Transpose() * D * B;

            return Ke;
        }

        // Test 7 green
        // Beregning af global stivhedsmatrix
        public static Matrix<double> Global(Mesh mesh)
        {
            // Bygger (Build) matrix fyldt med 0.
            Matrix<double> K = Matrix<double>.Build.Dense(mesh.DofCount, mesh.DofCount);

            foreach(CST cst in mesh.Elementer)
            {
                Node2Dof n1 = mesh.FetchNode(cst.N1Id);
                Node2Dof n2 = mesh.FetchNode(cst.N2Id);
                Node2Dof n3 = mesh.FetchNode(cst.N3Id);

                Matrix<double> ke = Ke(n1, n2, n3, cst);

                //Et elements DOF og deres placering i det globade matrix bestemmes.
                int[] dof = {
                    mesh.FetchDofX(cst.N1Id),
                    mesh.FetchDofY(cst.N1Id),
                    mesh.FetchDofX(cst.N2Id),
                    mesh.FetchDofY(cst.N2Id),
                    mesh.FetchDofX(cst.N3Id),
                    mesh.FetchDofY(cst.N3Id)
                };

                // Antal KeCST DOF er 6
                for (int r = 0; r < 6; r++) {
                    for (int c = 0; c < 6; c++) {
                        // Adderer elementets værdier på den globale matrix, her er += anvendt siden der er overlap.
                        K[dof[r], dof[c]] += ke[r, c];
                    }
                }
            }
            return K;
        }

        // Test 8 green
        // Randbetingelser
        public static Vector<double> Løs(Matrix<double> k, Vector<double> f, Dictionary<int, double> rbDict)
        {
            // Kopier de originale matricer.
            Matrix<double> K = k.Clone();
            Vector<double> F = f.Clone();

            // Flytter led med kendte forskydninger over på højre side; F =  - K[u,rb] * u_rb
            foreach (var rb in rbDict)
            {
                for (int r = 0; r < F.Count; r++)
                    F[r] -= K[r, rb.Key] * rb.Value;

            }

            foreach (var rb in rbDict)
            {
                // For hver index i F.
                for (int i = 0; i < F.Count; i++)
                {
                    // Erstatter hele kolonne og række med værdien af randbetingelsen af samme index i kraftvektoren. F.eks. F[2] = 0 => Alle K[2,..] = 0 & Alle K[..,2] = 0
                    K[rb.Key, i] = 0.0;
                    K[i, rb.Key] = 0.0;
                }


                //Hvis man holder sig til eksemplet herover så er F[,2,2] = 1.
                K[rb.Key, rb.Key] = 1.0;
                F[rb.Key] = rb.Value;

                // Nu er 1 den eneste værdi på kollonen og rækken så u[2]*1=0
            }


            // Anvender MathNet's solve funktion (LU-dekomposition) Kilde: https://numerics.mathdotnet.com/LinearEquations
            return K.Solve(F);
        }

        //Test 9 green
        // Spænding i et element er Hookes lov:
        // sigma = D * epsilon
        // sigma = D * B * u_e.
        // Returnerer [sigma_x, sigma_y, tau_xy]. //Sigma er normalspænding og tau er forskydningspænding (shear)
        public static Vector<double> Spænding(Mesh mesh, CST cst, Vector<double> u)
        {
            Node2Dof n1 = mesh.FetchNode(cst.N1Id);
            Node2Dof n2 = mesh.FetchNode(cst.N2Id);
            Node2Dof n3 = mesh.FetchNode(cst.N3Id);

            // Henter elementets 6 forskydninger ud af den globale vektor.
            Vector<double> ue = DenseVector.OfArray(new double[] {
            u[mesh.FetchDofX(cst.N1Id)], u[mesh.FetchDofY(cst.N1Id)],
            u[mesh.FetchDofX(cst.N2Id)], u[mesh.FetchDofY(cst.N2Id)],
            u[mesh.FetchDofX(cst.N3Id)], u[mesh.FetchDofY(cst.N3Id)] });

            var sigma = D(cst.E, cst.nu) * B(n1, n2, n3) * ue;

            return sigma;
        }

        //Test 9 green
        // Von Mises-spænding for plan spænding.
        public static double VonMises(Vector<double> s)
        {
            return Math.Sqrt(s[0] * s[0] - s[0] * s[1] + s[1] * s[1] + 3 * s[2] * s[2]);
        }

        //Test 10 green: farver
        public static Color Spektrum(double t)
        {
            Color c; 
            t = Math.Clamp(t, 0.0, 1.0);
            if (t < 0.5) // Blue -> Green
                c = Color.FromArgb(0, (int)(255 * t), (int)(255 - 255 * t));
            else //Green -> Blue
                c = Color.FromArgb((int)(255 * t), (int)(255 - 255 * t), 0);
            return c;
        }

        // Test 11 green
        // Gitterlinjer: antal[z] ens elementer mellem grænser[z] og grænser[z+1].
        public static double[] Linjer(double[] grænser, int[] antal)
        {
            var l = new List<double>();
            l.Add(grænser[0]);
            for (int z = 0; z < antal.Length; z++)
            {
                double a = grænser[z], b = grænser[z + 1];
                for (int i = 1; i <= antal[z]; i++)
                {
                    // Sidste punkt = grænsen (undgår afrundingsfejl).
                    if (i == antal[z]) l.Add(b);
                    else l.Add(a + (b - a) * i / antal[z]);
                }
            }
            return l.ToArray();
        }

        // Antal elementer af størrelse ca. h i en zone (mindst 1).
        private static int Antal(double længde, double h)
        {
            return Math.Max(1, (int)Math.Round(længde / h));
        }

        // Node-id for gitterpunkt (i,j). Noden oprettes første gang.
        private static int HentNode(int[,] idx, List<Node2Dof> noder, double[] xl, double[] yl, int i, int j)
        {
            if (idx[i, j] == -1)
            {
                idx[i, j] = noder.Count;
                noder.Add(new Node2Dof(noder.Count, xl[i] * 1e-3, yl[j] * 1e-3)); // mm -> m
            }
            return idx[i, j];
        }

        // Test 12 green
        // Vinkelbeslaget set fra siden. Gitterlinjerne regnes i mm, noderne gemmes i m.
        // 
        //    #
        //    #   lodret ben (mod bjælken): x = 0..3, y = 0..70
        //    #
        //    #######   vandret ben: x = 0..70, y = 0..3
        //  
        // nt: elementer gennem tykkelsen. Nettet er fint ved knækket, bjælkekanten (y = 50) og klemmen.
        public static Mesh Vinkelbeslag(int nt, double xKlemme, double bKlemme, double dybde, double E, double nu)
        {
            double dt = 3.0 / nt;      // Elementstørrelse gennem tykkelsen [mm]
            double h1 = 1.6 * dt;      // Omkring knæk og bjælkekant
            double h2 = 4.0 * dt;      // Langs det vandrette ben
            double hv = 5.0 * dt;      // Langs den øverste del af det lodrette ben
            double x1 = xKlemme - bKlemme / 2; // Klemmens kontakt
            double x2 = xKlemme + bKlemme / 2;

            // Klemmens kanter og bjælkekanten er zonegrænser, så der ligger noder dér.
            double[] xl = Linjer(new double[] { 0, 3, 12, x1, x2, 70 },
                new int[] { nt, Antal(9, h1), Antal(x1 - 12, h2), Antal(bKlemme, h2), Antal(70 - x2, h2) });
            double[] yl = Linjer(new double[] { 0, 3, 12, 42, 50, 70 },
                new int[] { nt, Antal(9, h1), Antal(30, hv), Antal(8, h1), Antal(20, hv) });

            // idx[i,j] = node-id, -1 hvis ikke oprettet endnu.
            int[,] idx = new int[xl.Length, yl.Length];
            for (int i = 0; i < xl.Length; i++)
                for (int j = 0; j < yl.Length; j++)
                    idx[i, j] = -1;

            var noder = new List<Node2Dof>();
            var elementer = new List<CST>();
            int id = 0;

            for (int i = 0; i < xl.Length - 1; i++)
            {
                for (int j = 0; j < yl.Length - 1; j++)
                {
                    // Feltet er med hvis midten ligger i et af benene.
                    double mx = (xl[i] + xl[i + 1]) / 2;
                    double my = (yl[j] + yl[j + 1]) / 2;
                    if (mx > 3 && my > 3) continue;

                    int bl = HentNode(idx, noder, xl, yl, i, j);
                    int br = HentNode(idx, noder, xl, yl, i + 1, j);
                    int tr = HentNode(idx, noder, xl, yl, i + 1, j + 1);
                    int tl = HentNode(idx, noder, xl, yl, i, j + 1);

                    // 2 trekanter pr. felt, mod uret.
                    elementer.Add(new CST(id++, bl, br, tl, dybde, E, nu));
                    elementer.Add(new CST(id++, br, tr, tl, dybde, E, nu));
                }
            }
            return new Mesh(noder, elementer);
        }

        // Test 13 green
        // F [N] fordeles jævnt under klemmen på det vandrette bens overside (y = 3 mm), nedad.
        public static Vector<double> Last(Mesh mesh, double F, double xKlemme, double bKlemme)
        {
            Vector<double> f = Vector<double>.Build.Dense(mesh.DofCount);
            double x1 = (xKlemme - bKlemme / 2) * 1e-3;
            double x2 = (xKlemme + bKlemme / 2) * 1e-3;

            // Noderne under klemmen, sorteret efter x.
            var kontakt = new List<Node2Dof>();
            foreach (Node2Dof n in mesh.Noder)
            {
                if (Math.Abs(n.Y - 3e-3) < 1e-9 && n.X >= x1 - 1e-9 && n.X <= x2 + 1e-9)
                    kontakt.Add(n);
            }
            kontakt.Sort((a, b) => a.X.CompareTo(b.X));

            // Hver delstrækning bærer last efter længde, delt lige mellem de to noder.
            for (int i = 0; i < kontakt.Count - 1; i++)
            {
                double kraft = F * (kontakt[i + 1].X - kontakt[i].X) / (x2 - x1);
                f[mesh.FetchDofY(kontakt[i].Id)] -= kraft / 2;      // negativ y = nedad
                f[mesh.FetchDofY(kontakt[i + 1].Id)] -= kraft / 2;
            }
            return f;
        }

        // Test 14 green
        // Det lodrette ben fastholdes i x og y fra bjælkens underkant (y >= yBjælke [m]) og op, dvs. de øverste 20 mm.
        public static Dictionary<int, double> Indspænding(Mesh mesh, double yBjælke)
        {
            var rb_dict = new Dictionary<int, double>();
            foreach (Node2Dof n in mesh.Noder)
            {
                if (Math.Abs(n.X) < 1e-9 && n.Y >= yBjælke - 1e-9)
                {
                    rb_dict[mesh.FetchDofX(n.Id)] = 0.0;
                    rb_dict[mesh.FetchDofY(n.Id)] = 0.0;
                }
            }
            return rb_dict;
        }

        // Tegner nettet farvet efter von Mises (rød = maxSpænding). forstør overdriver forskydningerne.
        public static void TegnMesh(Graphics g, Mesh mesh, Vector<double> u, double forstør, double maxSpænding, Size størrelse)
        {
            // Position af hver node efter deformation [m].
            var pos = new Dictionary<int, PointF>();
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            foreach (Node2Dof n in mesh.Noder)
            {
                double x = n.X + forstør * u[mesh.FetchDofX(n.Id)];
                double y = n.Y + forstør * u[mesh.FetchDofY(n.Id)];
                pos[n.Id] = new PointF((float)x, (float)y);
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }

            // Skalering fra meter til pixels. Windows' y-akse peger nedad, så y spejles.
            double skala = Math.Min((størrelse.Width - 80) / (maxX - minX), (størrelse.Height - 80) / (maxY - minY));

            double maxVm = 0;
            foreach (CST cst in mesh.Elementer)
            {
                double vm = VonMises(Spænding(mesh, cst, u));
                maxVm = Math.Max(maxVm, vm);

                PointF[] hjørner = new PointF[3];
                int[] ids = { cst.N1Id, cst.N2Id, cst.N3Id };
                for (int i = 0; i < 3; i++)
                {
                    hjørner[i] = new PointF(
                        (float)(40 + (pos[ids[i]].X - minX) * skala),
                        (float)(størrelse.Height - 40 - (pos[ids[i]].Y - minY) * skala));
                }

                using (var pensel = new SolidBrush(Spektrum(vm / maxSpænding)))
                {
                    g.FillPolygon(pensel, hjørner);
                }
                // Kantlinjer er kun med ved få elementer, ellers dækker de farverne.
                if (mesh.Elementer.Count < 400)
                    g.DrawPolygon(Pens.Black, hjørner);
            }

            g.DrawString($"Rød = {maxSpænding / 1e6:F0} MPa. Største von Mises = {maxVm / 1e6:F1} MPa. Forstørrelse x{forstør}.",
                SystemFonts.DefaultFont, Brushes.Black, 5, 5);
        }


    }
    // Resultatet af en simulering.
    public class Simulering
    {
        public Mesh Mesh;
        public Vector<double> U1;   // Forskydninger [m] ved 1 N. Lineært system, så de skaleres med lasten.
        public int MålNode;         // Noden på oversiden under klemmens midte.

        public Simulering(Mesh mesh, Vector<double> u1, int målNode)
        {
            Mesh = mesh;
            U1 = u1;
            MålNode = målNode;
        }

        // Forskydning i x [mm] ved lasten F [N].
        public double Ux(double F)
        {
            return U1[Mesh.FetchDofX(MålNode)] * F * 1000;
        }

        // Forskydning nedad [mm] ved lasten F [N]. Nedad regnes positiv, som i målingerne.
        public double Uy(double F)
        {
            return -U1[Mesh.FetchDofY(MålNode)] * F * 1000;
        }
    }

    // Forsøget: vinkelbeslag på en bjælke, klemme på det vandrette ben, spand i klemmen.
    public static class Forsøg
    {
        // Mål. xKlemme og bKlemme er skønnet ud fra billeder og skal måles.
        public const double xKlemme = 47.5;   // [mm] Afstand fra bjælken til midten af klemmens kontakt.
        public const double bKlemme = 23.0;   // [mm] Træklodsens kontaktlængde.
        public const double dybde = 0.055;    // [m] Beslagets bredde (ind i papirets plan).
        public const double yBjælke = 0.050;  // [m] Bjælkens underkant over beslagets underside. Over den er benet fastholdt (20 mm), under den er det frit (50 mm).
        public const double g = 9.82;         // [m/s^2] Samme værdi som i regnearket.

        // Målinger fra regnearket (Eksperiement.xlsx). Forskydningerne er relative til 0 kg.
        public static double[] masse = { 5, 10, 15, 20 };      // [kg]
        public static double[] målX = { 0.5, 1.1, 2.2, 3.0 };  // [mm]
        public static double[] målY = { 1.9, 2.4, 3.7, 5.1 };  // [mm] Rettet: 0 ved 0 kg, dvs. y - 4.4

        // Løser systemet én gang for 1 N.
        public static Simulering Beregn(int nt)
        {
            Mesh mesh = CstBeregn.Vinkelbeslag(nt, xKlemme, bKlemme, dybde, Test.S250GD.E, Test.S250GD.nu);
            Matrix<double> K = CstBeregn.Global(mesh);
            Vector<double> F1 = CstBeregn.Last(mesh, 1.0, xKlemme, bKlemme);
            Dictionary<int, double> rb_dict = CstBeregn.Indspænding(mesh, yBjælke);

            Vector<double> u1 = CstBeregn.Løs(K, F1, rb_dict);

            // Målepunkt: noden på oversiden (y = 3 mm) tættest på klemmens midte.
            int mål = 0;
            double bedst = double.MaxValue;
            foreach (Node2Dof n in mesh.Noder)
            {
                double d = Math.Abs(n.X - xKlemme * 1e-3) + Math.Abs(n.Y - 3e-3);
                if (d < bedst) { bedst = d; mål = n.Id; }
            }
            return new Simulering(mesh, u1, mål);
        }

        public static string[] Kolonner = { "m [kg]", "ux sim [mm]", "ux målt [mm]", "uy sim [mm]", "uy målt [mm]", "uy sim/målt" };

        // Simulering og måling for hver masse.
        public static List<string[]> Rækker(Simulering sim)
        {
            var rækker = new List<string[]>();
            for (int i = 0; i < masse.Length; i++)
            {
                double F = masse[i] * g;
                double uy = sim.Uy(F);
                rækker.Add(new string[] {
                    masse[i].ToString(),
                    Math.Abs(sim.Ux(F)).ToString("G4"),
                    målX[i].ToString(),
                    uy.ToString("G4"),
                    målY[i].ToString(),
                    (uy / målY[i]).ToString("G3") });
            }
            return rækker;
        }
    }
}
