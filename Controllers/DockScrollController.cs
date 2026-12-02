using System;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;

namespace KageDock.Controllers
{
    public sealed class DockScrollController : IDisposable
    {
        private readonly ScrollViewer _scrollViewer;
        private TaskCompletionSource<bool>? _scrollToTopCompletion;
        private double _targetScroll;
        private bool _scrollRenderingAttached;
        private const double NominalFrameSeconds = 1.0 / 60.0;
        private const double MaxFrameSeconds = 0.05;
        private TimeSpan _lastRenderingTime = TimeSpan.MinValue;
        private bool _disposed;

        public DockScrollController(ScrollViewer scrollViewer)
        {
            _scrollViewer = scrollViewer;

            _scrollViewer.PreviewMouseWheel += OnPreviewMouseWheel;
        }

        private void OnPreviewMouseWheel(
            object sender,
            MouseWheelEventArgs e)
        {
            if (_disposed)
                return;

            e.Handled = true;

            double baseOffset = _scrollRenderingAttached
                ? _targetScroll
                : _scrollViewer.VerticalOffset;

            double maxOffset = Math.Max(
                0,
                _scrollViewer.ExtentHeight - _scrollViewer.ViewportHeight);

            _targetScroll = Math.Clamp(
                baseOffset - e.Delta * 0.65,
                0,
                maxOffset);

            if (!_scrollRenderingAttached)
            {
                CompositionTarget.Rendering += SmoothScroll_Rendering;
                _scrollRenderingAttached = true;
            }
        }
        public Task ScrollToTopAsync()
        {
            return ScrollToOffsetAsync(0);
        }

        public Task ScrollToOffsetAsync(double targetOffset)
        {
            if (_disposed || !_scrollViewer.IsVisible)
                return Task.CompletedTask;

            double maxOffset = Math.Max(
                0,
                _scrollViewer.ExtentHeight - _scrollViewer.ViewportHeight);

            _targetScroll = Math.Clamp(targetOffset, 0, maxOffset);

            if (Math.Abs(_scrollViewer.VerticalOffset - _targetScroll) < 0.5)
            {
                if (_scrollRenderingAttached)
                    StopSmoothScroll(true);

                return Task.CompletedTask;
            }

            var completion = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            _scrollToTopCompletion?.TrySetResult(false);
            _scrollToTopCompletion = completion;

            if (!_scrollRenderingAttached)
            {
                CompositionTarget.Rendering += SmoothScroll_Rendering;
                _scrollRenderingAttached = true;
            }

            return completion.Task;
        }
        private void SmoothScroll_Rendering(object? sender, EventArgs e)
        {
            if (_disposed)
            {
                StopSmoothScroll();
                return;
            }

            if (!_scrollViewer.IsVisible)
            {
                StopSmoothScroll();
                return;
            }

            TimeSpan renderingTime = ((RenderingEventArgs)e).RenderingTime;

            double elapsed;

            if (_lastRenderingTime == TimeSpan.MinValue)
            {
                // First frame of a scroll burst: move immediately.
                elapsed = NominalFrameSeconds;
            }
            else
            {
                // Ignore duplicate or out-of-order rendering timestamps.
                if (renderingTime <= _lastRenderingTime)
                    return;

                // Clamp long gaps to prevent a large jump after a hitch.
                elapsed = Math.Min(
                    (renderingTime - _lastRenderingTime).TotalSeconds,
                    MaxFrameSeconds);
            }

            _lastRenderingTime = renderingTime;

            double maxOffset = Math.Max(
                0,
                _scrollViewer.ExtentHeight - _scrollViewer.ViewportHeight);

            _targetScroll = Math.Clamp(_targetScroll, 0, maxOffset);

            double current = _scrollViewer.VerticalOffset;
            double difference = _targetScroll - current;

            if (Math.Abs(difference) < 0.5)
            {
                _scrollViewer.ScrollToVerticalOffset(_targetScroll);
                StopSmoothScroll(true);
                return;
            }

            // Frame-rate-independent smoothing.
            double blend = 1.0 - Math.Exp(-14.0 * elapsed);

            _scrollViewer.ScrollToVerticalOffset(
                current + difference * blend);
        }

        private void StopSmoothScroll(bool completed = false)
        {
            if (_scrollRenderingAttached)
            {
                CompositionTarget.Rendering -= SmoothScroll_Rendering;
                _scrollRenderingAttached = false;
            }

            _lastRenderingTime = TimeSpan.MinValue;

            _scrollToTopCompletion?.TrySetResult(completed);
            _scrollToTopCompletion = null;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            _scrollViewer.PreviewMouseWheel -= OnPreviewMouseWheel;

            StopSmoothScroll();
        }
    }
}
