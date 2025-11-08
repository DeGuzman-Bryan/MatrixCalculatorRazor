using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DeterminantCalculatorRazor.Pages
{
    public class PrivacyModel : PageModel
    {
        private readonly ILogger<PrivacyModel> _logger;

        public PrivacyModel(ILogger<PrivacyModel> logger)
        {
            _logger = logger;
        }

        [BindProperty]
        public int Rows { get; set; } = 3;

        [BindProperty]
        public int Cols { get; set; } = 3;

        [BindProperty]
        public string ReductionType { get; set; } = "RREF"; // NEW: REF or RREF

        [BindProperty]
        public double[][]? Matrix { get; set; }

        public double[,]? ResultMatrix { get; set; }

        public void OnGet()
        {
            InitializeMatrix();
        }

        public void OnPost(string action)
        {
            if (action == "resize")
            {
                InitializeMatrix();
            }
            else if (action == "calculate" && Matrix != null)
            {
                double[,] mat = new double[Rows, Cols];
                for (int i = 0; i < Rows; i++)
                    for (int j = 0; j < Cols; j++)
                        mat[i, j] = Matrix[i][j];

                ResultMatrix = ReductionType == "REF" ? ComputeREF(mat) : ComputeRREF(mat);
            }
        }

        private void InitializeMatrix()
        {
            Matrix = new double[Rows][];
            for (int i = 0; i < Rows; i++)
                Matrix[i] = new double[Cols];
        }

        private double[,] ComputeRREF(double[,] matrix)
        {
            // Original RREF logic
            int rowCount = matrix.GetLength(0);
            int colCount = matrix.GetLength(1);
            double[,] result = (double[,])matrix.Clone();

            int lead = 0;
            for (int r = 0; r < rowCount; r++)
            {
                if (lead >= colCount)
                    break;

                int i = r;
                while (Math.Abs(result[i, lead]) < 1e-10)
                {
                    i++;
                    if (i == rowCount)
                    {
                        i = r;
                        lead++;
                        if (lead == colCount)
                            return result;
                    }
                }

                // Swap rows
                for (int j = 0; j < colCount; j++)
                    (result[r, j], result[i, j]) = (result[i, j], result[r, j]);

                // Normalize row
                double div = result[r, lead];
                if (Math.Abs(div) > 1e-10)
                    for (int j = 0; j < colCount; j++)
                        result[r, j] /= div;

                // Make other rows 0 in this column
                for (int k = 0; k < rowCount; k++)
                {
                    if (k != r)
                    {
                        double mult = result[k, lead];
                        for (int j = 0; j < colCount; j++)
                            result[k, j] -= mult * result[r, j];
                    }
                }
                lead++;
            }

            return result;
        }

        private double[,] ComputeREF(double[,] matrix)
        {
            // REF: like RREF but without making leading entries 1 or clearing above
            int rowCount = matrix.GetLength(0);
            int colCount = matrix.GetLength(1);
            double[,] result = (double[,])matrix.Clone();

            int lead = 0;
            for (int r = 0; r < rowCount; r++)
            {
                if (lead >= colCount)
                    break;

                int i = r;
                while (Math.Abs(result[i, lead]) < 1e-10)
                {
                    i++;
                    if (i == rowCount)
                    {
                        i = r;
                        lead++;
                        if (lead == colCount)
                            return result;
                    }
                }

                // Swap rows
                for (int j = 0; j < colCount; j++)
                    (result[r, j], result[i, j]) = (result[i, j], result[r, j]);

                // Eliminate below only
                for (int k = r + 1; k < rowCount; k++)
                {
                    double mult = result[k, lead] / result[r, lead];
                    for (int j = 0; j < colCount; j++)
                        result[k, j] -= mult * result[r, j];
                }
                lead++;
            }

            return result;
        }
    }
}
