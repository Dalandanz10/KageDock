
using System;
using System.Windows;
using System.Windows.Media;

namespace KageDock.Views
{
    public partial class DockWindow
    {
        // Sizes are for the host (DockRevealHost), which is the outer silhouette.
        private const double SilhouetteCollapsedHeight = 30;
        private const double SilhouetteCollapsedShoulder = 7;
        private const double SilhouetteExpandedShoulder = 20;
        private const double SilhouetteCollapsedBottomRadius = 10;
        private const double SilhouetteExpandedBottomRadius = 28;

        // Height range above the collapsed height over which the radii grow.
        private const double SilhouetteGrowthRange = 150;

        // Half of the 1 px rim stroke: keeps the stroke fully inside the outline.
        private const double SilhouetteRimInset = 0.5;
        
        private double _silhouetteWidth = -1;
        private double _silhouetteHeight = -1;
        private double _silhouetteOffsetX = -1;

        private void InitializeSilhouette()
        {
            // Preserve the existing content inset for now.
            DockRevealHost.SizeChanged -= DockRevealHost_SizeChanged;
            DockRevealHost.SizeChanged += DockRevealHost_SizeChanged;

            RootDockGrid.SizeChanged -= RootDockGrid_SizeChanged;
            RootDockGrid.SizeChanged += RootDockGrid_SizeChanged;

            double hostWidth = DockRevealHost.ActualWidth > 0
                ? DockRevealHost.ActualWidth
                : DockRevealHost.Width;

            double hostHeight = DockRevealHost.ActualHeight > 0
                ? DockRevealHost.ActualHeight
                : DockRevealHost.Height;

            UpdateSilhouette(hostWidth, hostHeight);

        #if DEBUG
            AttachHoverDiagnostics();
        #endif
        }

        // Event-driven: runs only when the host's size actually changes.
        private void DockRevealHost_SizeChanged(
            object sender,
            SizeChangedEventArgs e)
        {
            UpdateSilhouette(e.NewSize.Width, e.NewSize.Height);
        }

        private void RootDockGrid_SizeChanged(
            object sender,
            SizeChangedEventArgs e)
        {
            double hostWidth = DockRevealHost.ActualWidth > 0
                ? DockRevealHost.ActualWidth
                : DockRevealHost.Width;

            double hostHeight = DockRevealHost.ActualHeight > 0
                ? DockRevealHost.ActualHeight
                : DockRevealHost.Height;

            UpdateSilhouette(hostWidth, hostHeight);
        }

        private void UpdateSilhouette(double width, double height)
        {
            if (width <= 0 || height <= 0)
                return;

            double rootWidth = RootDockGrid.ActualWidth > 0
                ? RootDockGrid.ActualWidth
                : RootDockGrid.Width;

            if (rootWidth <= 0)
                return;

            // DockRevealHost is horizontally centered inside RootDockGrid.
            double offsetX = (rootWidth - width) / 2.0;

            if (Math.Abs(width - _silhouetteWidth) < 0.01 &&
                Math.Abs(height - _silhouetteHeight) < 0.01 &&
                Math.Abs(offsetX - _silhouetteOffsetX) < 0.01)
            {
                return;
            }

            _silhouetteWidth = width;
            _silhouetteHeight = height;
            _silhouetteOffsetX = offsetX;

            // Radii follow the host height, preserving the existing animation.
            double t = Math.Clamp(
                (height - SilhouetteCollapsedHeight) / SilhouetteGrowthRange,
                0, 1);

            double growth = t * t * (3 - 2 * t);

            double shoulder = SilhouetteCollapsedShoulder +
                (SilhouetteExpandedShoulder - SilhouetteCollapsedShoulder) * growth;

            double bottom = SilhouetteCollapsedBottomRadius +
                (SilhouetteExpandedBottomRadius - SilhouetteCollapsedBottomRadius) * growth;

            // Keep the arcs valid at any size.
            shoulder = Math.Min(shoulder, Math.Min(width / 4, height / 3));
            bottom = Math.Min(bottom, Math.Min((width - 2 * shoulder) / 2, height - shoulder));
            bottom = Math.Max(bottom, 1);

            // All consumers share the same root-coordinate outline.
            var dockOutline = BuildSilhouetteOutline(
                width, height, shoulder, bottom, false, offsetX);

            var dockRim = BuildSilhouetteRim(
                width, height, shoulder, bottom, false, offsetX);

            StripFill.Data = dockOutline;
            DockFill.Data = dockOutline;
            GlassTint.Data = dockOutline;
            GlassRim.Data = dockRim;

            // Clip the content using the same root-coordinate silhouette.
            DockContentLayer.Clip = dockOutline;
        }

        private static StreamGeometry BuildSilhouetteOutline(
            double w, double h, double s, double b,
            bool squareBottomLeft,
            double offsetX)
        {
            var geometry = new StreamGeometry();

            using (StreamGeometryContext ctx = geometry.Open())
            {
                ctx.BeginFigure(new System.Windows.Point(0, 0), true, true);

                // Top edge.
                ctx.LineTo(new System.Windows.Point(w, 0), true, false);

                // Right shoulder: concave arc centred at (w, s).
                ctx.ArcTo(
                    new System.Windows.Point(w - s, s),
                    new System.Windows.Size(s, s),
                    0, false, SweepDirection.Counterclockwise, true, false);

                // Right side.
                ctx.LineTo(new System.Windows.Point(w - s, h - b), true, false);

                // Bottom-right corner.
                ctx.ArcTo(
                    new System.Windows.Point(w - s - b, h),
                    new System.Windows.Size(b, b),
                    0, false, SweepDirection.Clockwise, true, false);

                // Bottom edge.
                ctx.LineTo(new System.Windows.Point(s + b, h), true, false);

                // Bottom-left corner.
                if (squareBottomLeft)
                {
                    ctx.LineTo(new System.Windows.Point(s, h), true, false);
                }
                else
                {
                    ctx.ArcTo(
                        new System.Windows.Point(s, h - b),
                        new System.Windows.Size(b, b),
                        0, false, SweepDirection.Clockwise, true, false);
                }

                // Left side.
                ctx.LineTo(new System.Windows.Point(s, s), true, false);

                // Left shoulder: concave arc centred at (0, s).
                ctx.ArcTo(
                    new System.Windows.Point(0, 0),
                    new System.Windows.Size(s, s),
                    0, false, SweepDirection.Counterclockwise, true, false);
            }
            geometry.Transform = new TranslateTransform(offsetX, 0);
            geometry.Freeze();
            return geometry;
        }

        // The outline inset by half the rim thickness, open (no top edge).
        private static StreamGeometry BuildSilhouetteRim(
            double w, double h, double s, double b,
            bool squareBottomLeft,
            double offsetX)
        {
            double i = SilhouetteRimInset;
            var geometry = new StreamGeometry();

            using (StreamGeometryContext ctx = geometry.Open())
            {
                // Starts just above the host top (hidden by the window edge).
                ctx.BeginFigure(new System.Windows.Point(0, -i), false, false);

                // Left shoulder.
                ctx.ArcTo(
                    new System.Windows.Point(s + i, s),
                    new System.Windows.Size(s + i, s + i),
                    0, false, SweepDirection.Clockwise, true, false);

                // Left side.
                ctx.LineTo(new System.Windows.Point(s + i, h - b), true, false);

                // Bottom-left corner.
                if (squareBottomLeft)
                {
                    ctx.LineTo(
                        new System.Windows.Point(s + i, h - i),
                        true, false);
                }
                else
                {
                    ctx.ArcTo(
                        new System.Windows.Point(s + b, h - i),
                        new System.Windows.Size(b - i, b - i),
                        0, false, SweepDirection.Counterclockwise, true, false);
                }

                // Bottom edge.
                ctx.LineTo(new System.Windows.Point(w - s - b, h - i), true, false);

                // Bottom-right corner.
                ctx.ArcTo(
                    new System.Windows.Point(w - s - i, h - b),
                    new System.Windows.Size(b - i, b - i),
                    0, false, SweepDirection.Counterclockwise, true, false);

                // Right side.
                ctx.LineTo(new System.Windows.Point(w - s - i, s), true, false);

                // Right shoulder.
                ctx.ArcTo(
                    new System.Windows.Point(w, -i),
                    new System.Windows.Size(s + i, s + i),
                    0, false, SweepDirection.Clockwise, true, false);
            }
            geometry.Transform = new TranslateTransform(offsetX, 0);
            geometry.Freeze();
            return geometry;
        }

#if DEBUG
        // Temporary: logs hover transitions so DockContentLayer hit testing can
        // be verified without touching the existing handlers.
        private void AttachHoverDiagnostics()
        {
            DockPanel.MouseEnter += (_, _) =>
                System.Diagnostics.Debug.WriteLine(
                    $"[Hover] DockPanel ENTER {DateTime.Now:HH:mm:ss.fff}");

            DockPanel.MouseLeave += (_, _) =>
                System.Diagnostics.Debug.WriteLine(
                    $"[Hover] DockPanel LEAVE {DateTime.Now:HH:mm:ss.fff} " +
                    $"(trigger over: {TopHoverTrigger.IsMouseOver})");

            TopHoverTrigger.MouseEnter += (_, _) =>
                System.Diagnostics.Debug.WriteLine(
                    $"[Hover] Trigger ENTER {DateTime.Now:HH:mm:ss.fff}");

            TopHoverTrigger.MouseLeave += (_, _) =>
                System.Diagnostics.Debug.WriteLine(
                    $"[Hover] Trigger LEAVE {DateTime.Now:HH:mm:ss.fff}");
        }
#endif
    }
}
