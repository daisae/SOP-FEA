namespace SOP_FEA
{
    using MathNet.Numerics.LinearAlgebra;
    using MathNet.Numerics.LinearAlgebra.Double;

    public partial class Form1 : Form
    {

        
        
        public Form1()
        {
            InitializeComponent();
        }
    }

    // Horisontall stang. Har 1 DOF og kan derfor ikke rotere.
    //Opbevarer variabler om noder, Youngs modulus og areal i en record. Record anvendes frem for class (mutable) da en record er immutable (Egenskaber har init ikke set og kan derfor ikke overskrives i værdi).
    public record Node(int id, int x);
    public record Element(int id, int p0, int p1, double E, double A);

    public record Betingelse(int id, double d);

    public static class StangBeregning
    {
        //Elementvis beregning af stivhedsmatricen
        public static Matrix<double> Beregn_Ke(Node n1, Node n2, Element element)
        {
            //Formål: Bestemme stivhedsmatrix for 1 element.
            //Bestemmer afstanden mellem noder.
            double l = Math.Abs(n1.x - n2.x);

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
            { 1, -1 },
            { -1, 1 } });

            return ke;

        }
        //Global beregning af stivhedsmatricen


    }



}
