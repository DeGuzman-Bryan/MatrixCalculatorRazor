using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace DeterminantCalculatorRazor.Pages
{
    public class DeterminantModel : PageModel
    {
        [BindProperty] public int Size { get; set; } = 3;
        [BindProperty] public string? MatrixJson { get; set; }
        [BindProperty] public string? Operation { get; set; }

        public double Result { get; private set; }
        public double[,]? ResultMatrix { get; private set; }
        public double[,]? InverseMatrix { get; private set; }
        public bool ResultSet { get; private set; }
        public string ResultMessageHtml { get; private set; } = "";

        public void OnGet() { }

        public IActionResult OnPostCalculate()
        {
            if (string.IsNullOrEmpty(Operation)) Operation = "Determinant";

            try
            {
                switch (Operation)
                {
                    case "Determinant":
                        HandleDeterminant();
                        break;
                    case "Inverse":
                        HandleInverse();
                        break;
                    case "Add":
                        HandleAddSubtract(true);
                        break;
                    case "Subtract":
                        HandleAddSubtract(false);
                        break;
                    case "Multiply":
                        HandleMultiply();
                        break;
                    case "CramersRule":
                        HandleCramersRule();
                        break;
                    default:
                        ResultMessageHtml = "Operation not recognized.";
                        break;
                }
            }
            catch (Exception ex)
            {
                ResultMessageHtml = $"<strong>Error:</strong> {ex.Message}";
            }

            ResultSet = true;
            return Page();
        }

        // ---------- OPERATIONS ----------

        private void HandleDeterminant()
        {
            var matrix = JsonSerializer.Deserialize<double[][]>(MatrixJson ?? "[]") ?? [];
            Result = ComputeDeterminant(To2D(matrix));
        }

        private void HandleInverse()
        {
            var matrix = JsonSerializer.Deserialize<double[][]>(MatrixJson ?? "[]") ?? [];
            var m = To2D(matrix);
            double det = ComputeDeterminant(m);
            if (Math.Abs(det) < 1e-10)
            {
                InverseMatrix = null;
                ResultMessageHtml = "<strong>Matrix has no inverse (determinant = 0)</strong>";
                return;
            }

            int n = m.GetLength(0);
            double[,] adj = new double[n, n];

            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    adj[j, i] = Math.Pow(-1, i + j) * ComputeDeterminant(Minor(m, i, j));

            InverseMatrix = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    InverseMatrix[i, j] = adj[i, j] / det;
        }

        private void HandleAddSubtract(bool add)
        {
            var payload = JsonSerializer.Deserialize<JsonElement>(MatrixJson ?? "{}");
            var A = To2D(payload.GetProperty("A").Deserialize<double[][]>() ?? []);
            var B = To2D(payload.GetProperty("B").Deserialize<double[][]>() ?? []);
            int n = A.GetLength(0);
            ResultMatrix = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    ResultMatrix[i, j] = add ? A[i, j] + B[i, j] : A[i, j] - B[i, j];
        }

        private void HandleMultiply()
        {
            var payload = JsonSerializer.Deserialize<JsonElement>(MatrixJson ?? "{}");
            var A = To2D(payload.GetProperty("A").Deserialize<double[][]>() ?? []);
            var B = To2D(payload.GetProperty("B").Deserialize<double[][]>() ?? []);

            int rowsA = A.GetLength(0), colsA = A.GetLength(1);
            int rowsB = B.GetLength(0), colsB = B.GetLength(1);

            if (colsA != rowsB)
            {
                ResultMessageHtml = "<strong>Matrix multiplication not possible (A’s columns ≠ B’s rows)</strong>";
                return;
            }

            ResultMatrix = new double[rowsA, colsB];
            for (int i = 0; i < rowsA; i++)
                for (int j = 0; j < colsB; j++)
                    for (int k = 0; k < colsA; k++)
                        ResultMatrix[i, j] += A[i, k] * B[k, j];
        }

        private void HandleCramersRule()
        {
            var payload = JsonSerializer.Deserialize<JsonElement>(MatrixJson ?? "{}");
            var A = To2D(payload.GetProperty("A").Deserialize<double[][]>() ?? []);
            var B = payload.GetProperty("B").Deserialize<double[]>() ?? [];

            int n = A.GetLength(0);
            double detA = ComputeDeterminant(A);

            if (Math.Abs(detA) < 1e-10)
            {
                ResultMessageHtml = "<strong>No unique solution (Det(A) = 0)</strong>";
                return;
            }

            string[] variableNames = { "x", "y", "z", "w", "v", "u" };
            string html = "<table border='1' cellpadding='5'><tr><th>Variable</th><th>Value</th></tr>";

            for (int i = 0; i < n; i++)
            {
                double[,] Ai = (double[,])A.Clone();
                for (int r = 0; r < n; r++)
                    Ai[r, i] = B[r];

                double detAi = ComputeDeterminant(Ai);
                double xi = detAi / detA;

                string varName = i < variableNames.Length ? variableNames[i] : $"x{i + 1}";
                html += $"<tr><td>{varName}</td><td>{xi:0.###}</td></tr>";
            }

            html += "</table>";
            ResultMessageHtml = html;
        }

        // ---------- HELPERS ----------

        private static double[,] To2D(double[][] arr)
        {
            int n = arr.Length, m = arr[0].Length;
            var res = new double[n, m];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                    res[i, j] = arr[i][j];
            return res;
        }

        private static double[,] Minor(double[,] m, int row, int col)
        {
            int n = m.GetLength(0);
            var res = new double[n - 1, n - 1];
            int r = 0;
            for (int i = 0; i < n; i++)
            {
                if (i == row) continue;
                int c = 0;
                for (int j = 0; j < n; j++)
                {
                    if (j == col) continue;
                    res[r, c++] = m[i, j];
                }
                r++;
            }
            return res;
        }

        private static double ComputeDeterminant(double[,] m)
        {
            int n = m.GetLength(0);
            var mat = (double[,])m.Clone();
            double det = 1;
            for (int i = 0; i < n; i++)
            {
                int pivot = i;
                for (int r = i + 1; r < n; r++)
                    if (Math.Abs(mat[r, i]) > Math.Abs(mat[pivot, i])) pivot = r;

                if (Math.Abs(mat[pivot, i]) < 1e-12) return 0;

                if (pivot != i)
                {
                    for (int c = 0; c < n; c++)
                        (mat[i, c], mat[pivot, c]) = (mat[pivot, c], mat[i, c]);
                    det = -det;
                }

                det *= mat[i, i];
                for (int r = i + 1; r < n; r++)
                {
                    double factor = mat[r, i] / mat[i, i];
                    for (int c = i; c < n; c++)
                        mat[r, c] -= factor * mat[i, c];
                }
            }
            return det;
        }
    }
}
