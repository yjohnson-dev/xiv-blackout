using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Blackout;

/// <summary>Draws the black fill and the reminder text.</summary>
internal sealed class Overlay
{
    private const float ReminderFadeMs = 600f;
    private const float Margin = 40f;

    private long placedCycle = -1;
    private Vector2 placement;
    private ReminderLine2Mode line2Mode;
    private long line2Second = -1;
    private string line2 = string.Empty;

    public void Draw(float alpha, Configuration config, BlackoutStatus status)
    {
        if (alpha <= 0f)
            return;

        var viewport = ImGui.GetMainViewport();
        var drawList = config.KeepPluginWindowsVisible
            ? ImGui.GetBackgroundDrawList()
            : ImGui.GetForegroundDrawList();
        drawList.AddRectFilled(viewport.Pos, viewport.Pos + viewport.Size, Rgba(0, alpha));

        if (alpha < 1f || !config.ReminderEnabled)
            return;

        long cycle;
        float fade;

        if (status.Reason == BlackoutReason.Preview)
        {
            // A preview shows the reminder at once, so the test looks like a real blackout.
            var total = BlackoutController.PreviewMs;
            var elapsed = Math.Clamp(status.BlackForMs, 0, total);
            fade = Math.Clamp(Math.Min(elapsed, total - elapsed) / ReminderFadeMs, 0f, 1f);
            cycle = 0;
        }
        else
        {
            var interval = config.ReminderIntervalSeconds * 1000L;
            var showMs = config.ReminderDurationMs;
            if (status.BlackForMs < interval)
                return;

            cycle = (status.BlackForMs - interval) / interval;
            var phase = (status.BlackForMs - interval) % interval;
            if (phase >= showMs)
                return;

            fade = Math.Clamp(Math.Min(phase, showMs - phase) / ReminderFadeMs, 0f, 1f);
        }

        var grey = (int)Math.Round(255.0 * config.ReminderBrightnessPct / 100.0);

        var line1 = config.ReminderLine1 ?? string.Empty;
        var line2 = config.ReminderLine2Enabled
            ? this.SecondLine(config.ReminderLine2Mode, status.BlackForMs)
            : string.Empty;

        if (line1.Length == 0 && line2.Length == 0)
            return;

        var size1 = line1.Length > 0 ? ImGui.CalcTextSize(line1) : Vector2.Zero;
        var size2 = line2.Length > 0 ? ImGui.CalcTextSize(line2) : Vector2.Zero;
        var spacing = size1.Y > 0 && size2.Y > 0 ? size1.Y * 0.4f : 0f;
        var block = new Vector2(Math.Max(size1.X, size2.X), size1.Y + spacing + size2.Y);

        // The text moves to a new position on each interval, so no pixel stays lit.
        if (cycle != this.placedCycle)
        {
            var random = new Random((int)cycle);
            this.placement = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
            this.placedCycle = cycle;
        }

        var room = Vector2.Max(Vector2.Zero, viewport.Size - block - new Vector2(Margin * 2));
        var origin = viewport.Pos + new Vector2(Margin) + (this.placement * room);

        var color = Rgba(grey, fade);
        var y = 0f;
        if (size1.Y > 0)
        {
            drawList.AddText(origin + new Vector2((block.X - size1.X) / 2, y), color, line1);
            y += size1.Y + spacing;
        }

        if (size2.Y > 0)
            drawList.AddText(origin + new Vector2((block.X - size2.X) / 2, y), color, line2);
    }

    private string SecondLine(ReminderLine2Mode mode, long blackForMs)
    {
        var second = blackForMs / 1000;
        if (mode != this.line2Mode || second != this.line2Second)
        {
            this.line2 = Strings.ReminderSecondLine(mode, blackForMs);
            this.line2Mode = mode;
            this.line2Second = second;
        }

        return this.line2;
    }

    private static uint Rgba(int grey, float alpha)
    {
        var a = (uint)Math.Clamp(alpha * 255f, 0f, 255f);
        var g = (uint)Math.Clamp(grey, 0, 255);
        return (a << 24) | (g << 16) | (g << 8) | g;
    }
}
