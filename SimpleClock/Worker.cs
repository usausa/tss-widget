namespace SimpleClock;

using SkiaSharp;

using TuringSmartScreenLib;
using TuringSmartScreenLib.Helpers.SkiaSharp;

public class Worker : BackgroundService
{
    // TODO
    private const int Margin = 2;
    private const int Digits = 4;

    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    private readonly ILogger<Worker> logger;

    private readonly Settings settings;

    public Worker(ILogger<Worker> logger, Settings settings)
    {
        this.logger = logger;
        this.settings = settings;
    }

    // ReSharper disable FunctionNeverReturns
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Simple clock start");

        while (!stoppingToken.IsCancellationRequested)
        {
#pragma warning disable CA1031
            try
            {
                await DisplayAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                logger.LogError(e, "Display failed.");
            }
#pragma warning restore CA1031

            await Task.Delay(RetryInterval, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async Task DisplayAsync(CancellationToken stoppingToken)
    {
        // Create screen
        using var screen = ScreenFactory.Create(Enum.Parse<ScreenType>(settings.Type), settings.Port);
        screen.SetBrightness(100);
        // TODO
        screen.Orientation = ScreenOrientation.ReverseLandscape;

        // Clear
        using var clearBuffer = screen.CreateBuffer();
        clearBuffer.Clear();
        if (!screen.DisplayBuffer(clearBuffer))
        {
            throw new IOException("Display failed.");
        }

        // Paint
        using var paint = new SKPaint();
        paint.IsAntialias = true;
        paint.Color = new SKColor(0, 200, 83);

        // Font
        using var font = new SKFont();
        // TODO
        font.Size = 192;

        // Calc image size
        var imageWidth = 0;
        var imageHeight = 0;
        for (var i = 0; i < 10; i++)
        {
            font.MeasureText($"{i}", out var rect);

            imageWidth = Math.Max(imageWidth, (int)Math.Floor(rect.Width));
            imageHeight = Math.Max(imageHeight, (int)Math.Floor(rect.Height));
        }

        imageWidth += Margin * 2;
        imageHeight += Margin * 2;

        // Create digit image
        var digitImages = new List<IScreenBuffer>();
        try
        {
            for (var i = 0; i < 10; i++)
            {
                using var bitmap = new SKBitmap(imageWidth, imageHeight);
                using var canvas = new SKCanvas(bitmap);
                canvas.Clear(SKColors.Black);
                canvas.DrawText($"{i}", Margin, imageHeight - Margin, SKTextAlign.Left, font, paint);
                canvas.Flush();

                var buffer = screen.CreateBuffer(imageWidth, imageHeight);
                digitImages.Add(buffer);
                buffer.ReadFrom(bitmap, 0, 0, imageWidth, imageHeight);
            }

            // Prepare display setting
            var baseX = (screen.Width - (imageWidth * Digits)) / 2;
            var baseY = (screen.Height / 2) - (imageHeight / 2);

            var previousValues = new int[Digits];
            for (var i = 0; i < previousValues.Length; i++)
            {
                previousValues[i] = Int32.MinValue;
            }

            // Display loop
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;
                var value = (now.Hour * 100) + now.Minute;
                for (var i = Digits - 1; i >= 0; i--)
                {
                    var number = value % 10;
                    if (previousValues[i] != number)
                    {
                        if (!screen.DisplayBuffer(baseX + (imageWidth * i), baseY, digitImages[number]))
                        {
                            throw new IOException("Display failed.");
                        }

                        previousValues[i] = number;
                    }

                    value /= 10;
                }

                await Task.Delay(100, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
        finally
        {
            foreach (var image in digitImages)
            {
                image.Dispose();
            }
        }
    }
    // ReSharper restore FunctionNeverReturns
}
