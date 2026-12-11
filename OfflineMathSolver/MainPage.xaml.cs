using AngouriMath;
using AngouriMath.Extensions;
using Plugin.Maui.OCR;

namespace OfflineMathSolver
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await OcrPlugin.Default.InitAsync();
        }

        private async void OnCaptureClicked(object sender, EventArgs e)
        {
            try
            {
                if (!MediaPicker.Default.IsCaptureSupported)
                {
                    await DisplayAlert("Ошибка", "Камера не поддерживается", "ОК");
                    return;
                }

                FileResult? photo = await MediaPicker.Default.CapturePhotoAsync();
                if (photo == null) return;

                var previewStream = await photo.OpenReadAsync();
                ImgPreview.Source = ImageSource.FromStream(() => previewStream);

                using var ocrStream = await photo.OpenReadAsync();
                using var memoryStream = new MemoryStream();
                await ocrStream.CopyToAsync(memoryStream);
                byte[] imageBytes = memoryStream.ToArray();

                LblResult.Text = "Распознаю текст...";

                var ocrResult = await OcrPlugin.Default.RecognizeTextAsync(imageBytes, tryHard: true);

                if (ocrResult.Success && !string.IsNullOrWhiteSpace(ocrResult.AllText))
                {
                    EntryEquation.Text = CleanMathText(ocrResult.AllText);
                    LblResult.Text = "Проверьте формулу и нажмите «Решить»";
                }
                else
                {
                    LblResult.Text = "Не удалось распознать. Попробуйте ближе и при хорошем свете.";
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка камеры", ex.Message, "ОК");
            }
        }

        private void OnSolveClicked(object sender, EventArgs e)
        {
            string input = EntryEquation.Text?.Trim() ?? "";

            if (string.IsNullOrEmpty(input))
            {
                LblResult.Text = "Введите или сфотографируйте выражение!";
                return;
            }

            try
            {
                if (input.Contains('='))
                {
                    var parts = input.Split('=');
                    if (parts.Length == 2)
                    {
                        Entity left = parts[0];
                        Entity right = parts[1];
                        Entity equation = left - right;

                        var vars = equation.Vars.ToList();
                        if (vars.Count > 0)
                        {
                            var targetVar = vars.First();
                            var solutions = equation.SolveEquation(targetVar);
                            LblResult.Text = $"{targetVar} ∈ {solutions.Stringize()}";
                        }
                        else
                        {
                            LblResult.Text = (left.EvalBoolean() == right.EvalBoolean()).ToString();
                        }
                    }
                    else
                    {
                        LblResult.Text = "Ошибка: слишком много знаков '='";
                    }
                }
                else
                {
                    Entity expr = input;
                    var simplified = expr.Simplify();
                    LblResult.Text = $"Упрощено: {simplified.Stringize()}\nЗначение: {expr.EvalNumerical()}";
                }
            }
            catch (Exception)
            {
                LblResult.Text = "Не удалось решить. Проверьте знаки (умножение пишите через * : 2*x).";
            }
        }

        private string CleanMathText(string raw)
        {
            return raw
                .Replace("\n", " ")
                .Replace("\r", "")
                .Replace("—", "-")
                .Replace("–", "-")
                .Replace("×", "*")
                .Replace("÷", "/")
                .Replace("х", "x")
                .Replace("Х", "x")
                .Trim();
        }
    }
}
