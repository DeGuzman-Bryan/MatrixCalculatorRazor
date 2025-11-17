using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeterminantCalculatorRazor.Pages
{
    // --- DATA STRUCTURE FOR MULTIPLICATION (FLEXIBLE DIMENSIONS) ---
    public class MultiplicationData
    {
        [JsonPropertyName("Operation")]
        public string Operation { get; set; } = "";

        [JsonPropertyName("MatrixA")]
        public List<List<double>>? MatrixA { get; set; }

        [JsonPropertyName("MatrixB")]
        public List<List<double>>? MatrixB { get; set; }

        [JsonPropertyName("RowsA")]
        public int RowsA { get; set; }

        [JsonPropertyName("ColsA")]
        public int ColsA { get; set; }

        [JsonPropertyName("RowsB")]
        public int RowsB { get; set; }

        [JsonPropertyName("ColsB")]
        public int ColsB { get; set; }
    }

    // --- DATA STRUCTURE FOR ADD/SUBTRACT (N x N) ---
    public class NbyN_OpData
    {
        [JsonPropertyName("Operation")]
        public string Operation { get; set; } = "";

        [JsonPropertyName("A")]
        public List<List<double>>? A { get; set; }

        [JsonPropertyName("B")]
        public List<List<double>>? B { get; set; }
    }

    // --- DATA STRUCTURE FOR CRAMER'S RULE (N x N) ---
    public class CramersRuleData
    {
        [JsonPropertyName("Operation")]
        public string Operation { get; set; } = "";

        [JsonPropertyName("A")]
        public List<List<double>>? A { get; set; }

        [JsonPropertyName("B")]
        public List<double>? B { get; set; }
    }

    // --- DATA STRUCTURE FOR DETERMINANT/INVERSE (N x N) ---
    public class SingleMatrixData
    {
        [JsonPropertyName("Operation")]
        public string Operation { get; set; } = "";

        [JsonPropertyName("Matrix")]
        public List<List<double>>? Matrix { get; set; }
    }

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
            if (string.IsNullOrEmpty(MatrixJson))
            {
                ResultMessageHtml = "Error: No matrix data submitted.";
                ResultSet = true;
                return Page();
            }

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
                ResultMessageHtml = $"<strong>Error during calculation:</strong> {ex.Message}";
            }

            ResultSet = true;
            return Page();
        }

        // ---------- OPERATIONS (N x N) ----------

        private void HandleDeterminant()
        {
            var data = JsonSerializer.Deserialize<SingleMatrixData>(MatrixJson);
            if (data == null || data.Matrix == null) throw new InvalidOperationException("Invalid input data for Determinant.");

            Result = ComputeDeterminant(To2D_NbyN(data.Matrix));
        }

        private void HandleInverse()
        {
            var data = JsonSerializer.Deserialize<SingleMatrixData>(MatrixJson);
            if (data == null || data.Matrix == null) throw new InvalidOperationException("Invalid input data for Inverse.");

            var m = To2D_NbyN(data.Matrix);

            // Validation: Must be square
            if (m.GetLength(0) != m.GetLength(1))
            {
                ResultMessageHtml = "<strong>Inverse operation requires a square matrix.</strong>";
                return;
            }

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
            var data = JsonSerializer.Deserialize<NbyN_OpData>(MatrixJson);

            if (data == null || data.A == null || data.B == null) throw new InvalidOperationException("Invalid input data for Add/Subtract.");

            var A = To2D_NbyN(data.A);
            var B = To2D_NbyN(data.B);

            // Addition/Subtraction requires N x N matrices of the same size
            int rowsA = A.GetLength(0), colsA = A.GetLength(1);
            int rowsB = B.GetLength(0), colsB = B.GetLength(1);

            if (rowsA != rowsB || colsA != colsB)
            {
                ResultMessageHtml = $"<strong>Matrix {data.Operation} not possible (matrices must be the same size).</strong>";
                return;
            }

            ResultMatrix = new double[rowsA, colsA];
            for (int i = 0; i < rowsA; i++)
                for (int j = 0; j < colsA; j++)
                    ResultMatrix[i, j] = add ? A[i, j] + B[i, j] : A[i, j] - B[i, j];
        }

        private void HandleCramersRule()
        {
            var data = JsonSerializer.Deserialize<CramersRuleData>(MatrixJson);

            if (data == null || data.A == null || data.B == null) throw new InvalidOperationException("Invalid input data for Cramer's Rule.");

            var A = To2D_NbyN(data.A);
            var B = data.B.ToArray();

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


        // ---------- HANDLE MULTIPLY (FLEXIBLE DIMENSIONS) ----------
        private void HandleMultiply()
        {
            var data = JsonSerializer.Deserialize<MultiplicationData>(MatrixJson);

            if (data == null || data.MatrixA == null || data.MatrixB == null) throw new InvalidOperationException("Invalid input data for Multiply.");

            // Use the dimensions supplied by JavaScript
            int rowsA = data.RowsA;
            int colsA = data.ColsA;
            int rowsB = data.RowsB;
            int colsB = data.ColsB;

            // Convert List<List<double>> to double[,] using flexible To2D helper
            var A = To2D_Flexible(data.MatrixA, rowsA, colsA);
            var B = To2D_Flexible(data.MatrixB, rowsB, colsB);

            // Core multiplication rule validation (ColsA must equal RowsB)
            if (colsA != rowsB)
            {
                ResultMessageHtml = "<strong>Matrix multiplication not possible (A’s columns ≠ B’s rows)</strong>";
                return;
            }

            // Result matrix size is RowsA x ColsB
            ResultMatrix = new double[rowsA, colsB];

            for (int i = 0; i < rowsA; i++) // Row of A
                for (int j = 0; j < colsB; j++) // Column of B
                {
                    double sum = 0;
                    for (int k = 0; k < colsA; k++) // Common dimension (ColsA or RowsB)
                    {
                        sum += A[i, k] * B[k, j];
                    }
                    ResultMatrix[i, j] = sum;
                }
        }
        // -------------------------------------------------------------


        // ---------- HELPERS ----------

        // Helper for N x N operations 
        private static double[,] To2D_NbyN(List<List<double>> arr)
        {
            if (arr == null || arr.Count == 0 || arr[0].Count == 0) return new double[0, 0];

            int rows = arr.Count;
            int cols = arr[0].Count;
            var res = new double[rows, cols];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    res[i, j] = arr[i][j];
                }
            }
            return res;
        }

        // Helper for Multiplication (Flexible dimensions)
        private static double[,] To2D_Flexible(List<List<double>> arr, int rows, int cols)
        {
            if (arr == null) arr = new List<List<double>>();

            var res = new double[rows, cols];

            for (int i = 0; i < rows; i++)
            {
                if (i >= arr.Count) break;

                for (int j = 0; j < cols; j++)
                {
                    if (j < arr[i].Count)
                    {
                        res[i, j] = arr[i][j];
                    }
                    else
                    {
                        res[i, j] = 0;
                    }
                }
            }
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
            if (n == 0) return 0;
            if (n == 1) return m[0, 0];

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
//REVISED