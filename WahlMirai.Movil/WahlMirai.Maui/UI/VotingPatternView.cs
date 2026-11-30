namespace WahlMirai.Maui.UI;

// Fondo de mosaico electoral idéntico a VotingPatternBackground.kt (10 símbolos vectoriales + micro-puntos)
public sealed class VotingPatternView : GraphicsView
{
    public VotingPatternView()
    {
        Drawable = new VotingPatternDrawable();
        InputTransparent = true;
    }

    private void OnThemeChanged(object? sender, EventArgs args) => Invalidate();

    protected override void OnHandlerChanging(HandlerChangingEventArgs args)
    {
        if (args.OldHandler is not null)
            ThemeManager.ThemeChanged -= OnThemeChanged;
        base.OnHandlerChanging(args);
        if (args.NewHandler is not null)
            ThemeManager.ThemeChanged += OnThemeChanged;
    }

    private sealed class VotingPatternDrawable : IDrawable
    {
        private const float TileSize = 340f;
        private const float BaseScale = TileSize / 400f;

        private static readonly (float X, float Y)[] Dots =
        [
            (90f, 40f), (190f, 40f), (290f, 40f),
            (40f, 120f), (140f, 120f), (240f, 120f), (340f, 120f),
            (90f, 200f), (190f, 200f), (290f, 200f),
            (40f, 280f), (140f, 280f), (240f, 280f), (340f, 280f),
            (90f, 360f), (190f, 360f), (290f, 360f)
        ];

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var strokeColor = ThemeManager.IsDark
                ? Color.FromRgba(255, 255, 255, 0.14f)
                : Color.FromRgba(0, 0, 0, 0.16f);
            var dotColor = ThemeManager.IsDark
                ? Color.FromRgba(255, 255, 255, 0.055f)
                : Color.FromRgba(0, 0, 0, 0.06f);

            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            for (var tileY = 0f; tileY < dirtyRect.Height + TileSize; tileY += TileSize)
            for (var tileX = 0f; tileX < dirtyRect.Width + TileSize; tileX += TileSize)
            {
                canvas.SaveState();
                canvas.Translate(tileX, tileY);
                canvas.Scale(BaseScale, BaseScale);
                DrawTile(canvas, strokeColor, dotColor);
                canvas.RestoreState();
            }
        }

        private static void DrawTile(ICanvas canvas, Color strokeColor, Color dotColor)
        {
            // Row 0 (y = 40)
            DrawAt(canvas, 40f, 40f, -8f, () => DrawBallotBox(canvas, strokeColor));
            DrawAt(canvas, 140f, 40f, 10f, () => DrawCheckCircle(canvas, strokeColor));
            DrawAt(canvas, 240f, 40f, -12f, () => DrawBallotPaper(canvas, strokeColor));
            DrawAt(canvas, 340f, 40f, 8f, () => DrawMegaphone(canvas, strokeColor));

            // Row 1 (y = 120)
            DrawAt(canvas, 90f, 120f, -6f, () => DrawRaisedHand(canvas, strokeColor));
            DrawAt(canvas, 190f, 120f, 8f, () => DrawCalendar(canvas, strokeColor));
            DrawAt(canvas, 290f, 120f, -10f, () => DrawIdCard(canvas, strokeColor));
            DrawAt(canvas, 390f, 120f, 12f, () => DrawSpeechBubble(canvas, strokeColor));

            // Row 2 (y = 200)
            DrawAt(canvas, 40f, 200f, -10f, () => DrawFlag(canvas, strokeColor));
            DrawAt(canvas, 140f, 200f, 14f, () => DrawSearchDoc(canvas, strokeColor));
            DrawAt(canvas, 240f, 200f, 6f, () => DrawBallotBox(canvas, strokeColor));
            DrawAt(canvas, 340f, 200f, -8f, () => DrawCheckCircle(canvas, strokeColor));

            // Row 3 (y = 280)
            DrawAt(canvas, 90f, 280f, 10f, () => DrawBallotPaper(canvas, strokeColor));
            DrawAt(canvas, 190f, 280f, -8f, () => DrawRaisedHand(canvas, strokeColor));
            DrawAt(canvas, 290f, 280f, -14f, () => DrawMegaphone(canvas, strokeColor));
            DrawAt(canvas, 390f, 280f, 6f, () => DrawCalendar(canvas, strokeColor));

            // Row 4 (y = 360)
            DrawAt(canvas, 40f, 360f, -12f, () => DrawSpeechBubble(canvas, strokeColor));
            DrawAt(canvas, 140f, 360f, 10f, () => DrawFlag(canvas, strokeColor));
            DrawAt(canvas, 240f, 360f, -6f, () => DrawSearchDoc(canvas, strokeColor));
            DrawAt(canvas, 340f, 360f, 8f, () => DrawIdCard(canvas, strokeColor));

            canvas.FillColor = dotColor;
            foreach (var (dx, dy) in Dots)
                canvas.FillCircle(dx, dy, 1.2f);
        }

        private static void DrawAt(ICanvas canvas, float x, float y, float degrees, Action drawFn)
        {
            canvas.SaveState();
            canvas.Translate(x, y);
            canvas.Rotate(degrees);
            drawFn();
            canvas.RestoreState();
        }

        private static void DrawBallotBox(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            canvas.DrawRoundedRectangle(-16f, -2f, 32f, 18f, 2f);
            canvas.DrawLine(-18f, -2f, 18f, -2f);
            canvas.StrokeSize = 2.2f;
            canvas.DrawLine(-7f, -2f, 7f, -2f);
            canvas.StrokeSize = 1.5f;
            canvas.DrawCircle(0f, 6f, 2f);
            canvas.DrawLine(0f, 8f, 0f, 11f);

            canvas.SaveState();
            canvas.Rotate(-6f);
            canvas.DrawRoundedRectangle(-5f, -12f, 10f, 11f, 1f);
            canvas.DrawLine(-2f, -8f, 2f, -8f);
            canvas.RestoreState();

            var hand = new PathF();
            hand.MoveTo(12f, -16f);
            hand.CurveTo(10f, -13f, 6f, -11f, 1f, -11f);
            hand.MoveTo(14f, -13f);
            hand.CurveTo(11f, -11f, 7f, -9f, 2f, -9f);
            hand.MoveTo(16f, -9f);
            hand.CurveTo(13f, -7f, 8f, -6f, 3f, -6f);
            canvas.DrawPath(hand);
        }

        private static void DrawCheckCircle(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            canvas.DrawCircle(0f, 0f, 14f);
            var check = new PathF();
            check.MoveTo(-7f, 0f);
            check.LineTo(-2f, 5f);
            check.LineTo(7f, -5f);
            canvas.DrawPath(check);
        }

        private static void DrawBallotPaper(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            var doc = new PathF();
            doc.MoveTo(-11f, -15f);
            doc.LineTo(5f, -15f);
            doc.LineTo(11f, -9f);
            doc.LineTo(11f, 15f);
            doc.LineTo(-11f, 15f);
            doc.Close();
            doc.MoveTo(5f, -15f);
            doc.LineTo(5f, -9f);
            doc.LineTo(11f, -9f);
            canvas.DrawPath(doc);
            canvas.DrawRoundedRectangle(-8f, -7f, 6f, 6f, 1f);
            var check = new PathF();
            check.MoveTo(-7f, -4f);
            check.LineTo(-5f, -2f);
            check.LineTo(-1f, -7f);
            canvas.DrawPath(check);
            canvas.DrawLine(1f, -4f, 8f, -4f);
            canvas.DrawRoundedRectangle(-8f, 3f, 6f, 6f, 1f);
            canvas.DrawLine(1f, 6f, 8f, 6f);
        }

        private static void DrawRaisedHand(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            var hand = new PathF();
            hand.MoveTo(-6f, 13f);
            hand.LineTo(-6f, 3f);
            hand.CurveTo(-6f, 1f, -4f, 0f, -2f, 0f);
            hand.CurveTo(-1f, 0f, 0f, 1f, 0f, 2f);
            hand.CurveTo(1f, 1f, 2f, 0f, 4f, 0f);
            hand.CurveTo(5f, 0f, 6f, 1f, 6f, 2f);
            hand.CurveTo(7f, 1f, 8f, 1f, 9f, 2f);
            hand.CurveTo(9.5f, 2.5f, 9.5f, 3.5f, 9.5f, 4.5f);
            hand.LineTo(9.5f, 7f);
            hand.CurveTo(9.5f, 10f, 7f, 13f, 4f, 13f);
            hand.Close();
            hand.MoveTo(-6f, 6f);
            hand.CurveTo(-8f, 6f, -10f, 4f, -9f, 2f);
            hand.CurveTo(-8f, 0f, -6f, 1f, -4f, 3f);
            canvas.DrawPath(hand);
            canvas.DrawLine(-6f, 13f, -6f, 17f);
            canvas.DrawLine(4f, 13f, 4f, 17f);
            canvas.StrokeSize = 1.2f;
            canvas.DrawLine(-1f, 2f, -1f, 7f);
            canvas.DrawLine(4f, 2f, 4f, 7f);
        }

        private static void DrawMegaphone(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            var cone = new PathF();
            cone.MoveTo(-8f, -3f);
            cone.LineTo(6f, -10f);
            cone.LineTo(6f, 10f);
            cone.LineTo(-8f, 3f);
            cone.Close();
            canvas.DrawPath(cone);
            canvas.DrawRoundedRectangle(-12f, -3f, 4f, 6f, 1f);
            var handle = new PathF();
            handle.MoveTo(-5f, 3f);
            handle.LineTo(-4f, 11f);
            handle.CurveTo(-4f, 12f, -3f, 13f, -2f, 13f);
            handle.LineTo(0f, 13f);
            handle.CurveTo(1f, 13f, 1.5f, 12f, 1f, 11f);
            handle.LineTo(-0.5f, 7f);
            canvas.DrawPath(handle);
            var waves = new PathF();
            waves.MoveTo(10f, -5f);
            waves.CurveTo(12f, -2f, 12f, 2f, 10f, 5f);
            waves.MoveTo(14f, -8f);
            waves.CurveTo(17f, -3f, 17f, 3f, 14f, 8f);
            canvas.DrawPath(waves);
        }

        private static void DrawCalendar(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            canvas.DrawRoundedRectangle(-13f, -11f, 26f, 24f, 3f);
            canvas.DrawLine(-13f, -4f, 13f, -4f);
            canvas.DrawLine(-7f, -14f, -7f, -9f);
            canvas.DrawLine(7f, -14f, 7f, -9f);
            canvas.DrawCircle(0f, 4f, 4.5f);
            var check = new PathF();
            check.MoveTo(-2f, 4f);
            check.LineTo(-0.5f, 5.5f);
            check.LineTo(2.5f, 2.5f);
            canvas.DrawPath(check);
            canvas.FillColor = strokeColor;
            canvas.FillCircle(-7f, 2f, 1f);
            canvas.FillCircle(7f, 2f, 1f);
            canvas.FillCircle(-7f, 8f, 1f);
            canvas.FillCircle(7f, 8f, 1f);
        }

        private static void DrawIdCard(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            canvas.DrawRoundedRectangle(-15f, -11f, 30f, 22f, 3f);
            canvas.DrawCircle(-7f, -3f, 3f);
            var shoulders = new PathF();
            shoulders.MoveTo(-11f, 5f);
            shoulders.CurveTo(-11f, 3f, -9f, 1f, -7f, 1f);
            shoulders.CurveTo(-5f, 1f, -3f, 3f, -3f, 5f);
            canvas.DrawPath(shoulders);
            canvas.DrawLine(2f, -5f, 11f, -5f);
            canvas.DrawLine(2f, -1f, 9f, -1f);
            canvas.DrawLine(2f, 3f, 7f, 3f);
            canvas.StrokeSize = 1.2f;
            canvas.DrawRoundedRectangle(-3f, -14f, 6f, 3f, 1f);
        }

        private static void DrawSpeechBubble(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            var bubble = new PathF();
            bubble.MoveTo(-13f, -9f);
            bubble.CurveTo(-13f, -13f, -9f, -14f, 0f, -14f);
            bubble.CurveTo(9f, -14f, 13f, -13f, 13f, -9f);
            bubble.LineTo(13f, 3f);
            bubble.CurveTo(13f, 7f, 9f, 8f, 0f, 8f);
            bubble.LineTo(-4f, 8f);
            bubble.LineTo(-8f, 12f);
            bubble.LineTo(-7f, 8f);
            bubble.LineTo(-9f, 8f);
            bubble.CurveTo(-13f, 8f, -13f, 7f, -13f, 3f);
            bubble.Close();
            canvas.DrawPath(bubble);
            var check = new PathF();
            check.MoveTo(-4f, -3f);
            check.LineTo(-1f, 0f);
            check.LineTo(5f, -6f);
            canvas.DrawPath(check);
        }

        private static void DrawFlag(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            canvas.DrawLine(-8f, -15f, -8f, 15f);
            canvas.DrawCircle(-8f, -15f, 1.5f);
            var flag = new PathF();
            flag.MoveTo(-8f, -13f);
            flag.CurveTo(-2f, -15f, 2f, -11f, 8f, -13f);
            flag.LineTo(8f, -2f);
            flag.CurveTo(2f, 0f, -2f, -4f, -8f, -2f);
            flag.Close();
            canvas.DrawPath(flag);
        }

        private static void DrawSearchDoc(ICanvas canvas, Color strokeColor)
        {
            canvas.StrokeColor = strokeColor;
            canvas.StrokeSize = 1.5f;
            var doc = new PathF();
            doc.MoveTo(-11f, -13f);
            doc.LineTo(2f, -13f);
            doc.LineTo(6f, -9f);
            doc.LineTo(6f, 7f);
            doc.LineTo(-11f, 7f);
            doc.Close();
            canvas.DrawPath(doc);
            canvas.DrawLine(-7f, -8f, -2f, -8f);
            canvas.DrawLine(-7f, -4f, 0f, -4f);
            canvas.DrawCircle(3f, 3f, 7f);
            canvas.StrokeSize = 2.2f;
            canvas.DrawLine(8f, 8f, 13f, 13f);
        }
    }
}
