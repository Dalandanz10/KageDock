using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace KageDock.Controllers
{
    public sealed class KageLoadingEyesController
    {
        private readonly FrameworkElement _leftEye;
        private readonly FrameworkElement _rightEye;
        private readonly FrameworkElement _leftClosedEye;
        private readonly FrameworkElement _rightClosedEye;
        private readonly FrameworkElement _glowHost;

        private readonly DispatcherTimer _blinkTimer;
        private readonly DispatcherTimer _doubleBlinkTimer;

        private readonly DropShadowEffect _glowEffect;

        private bool _isRunning;
        private bool _disposed;

        public KageLoadingEyesController(
            FrameworkElement leftEye,
            FrameworkElement rightEye,
            FrameworkElement leftClosedEye,
            FrameworkElement rightClosedEye,
            FrameworkElement glowHost)
        {
            _leftEye = leftEye;
            _rightEye = rightEye;
            _leftClosedEye = leftClosedEye;
            _rightClosedEye = rightClosedEye;
            _glowHost = glowHost;

            _blinkTimer = new DispatcherTimer(
                DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(5)
            };

            _blinkTimer.Tick += BlinkTimer_Tick;

            _doubleBlinkTimer = new DispatcherTimer(
                DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(350)
            };

            _doubleBlinkTimer.Tick += DoubleBlinkTimer_Tick;

            _glowEffect = new DropShadowEffect
            {
                Color = Colors.White,
                BlurRadius = 18,
                ShadowDepth = 0,
                Opacity = 0
            };

            _glowHost.Effect = _glowEffect;

            ResetEyes();
        }

        public void Start()
        {
            if (_disposed || _isRunning)
                return;

            _isRunning = true;

            ResetEyes();
            StartBreathingGlow();
            ScheduleNextBlink();
        }

        public void Stop()
        {
            if (!_isRunning)
                return;

            _isRunning = false;

            _blinkTimer.Stop();
            _doubleBlinkTimer.Stop();

            StopEyeAnimations();

            _glowEffect.BeginAnimation(
                DropShadowEffect.OpacityProperty,
                null);

            _glowEffect.Opacity = 0;

            ResetEyes();
        }

        private void ScheduleNextBlink()
        {
            if (!_isRunning)
                return;

            int delay = Random.Shared.NextDouble() < 0.85
                ? Random.Shared.Next(4000, 7001)
                : Random.Shared.Next(8000, 12001);

            _blinkTimer.Interval =
                TimeSpan.FromMilliseconds(delay);

            _blinkTimer.Start();
        }

        private void BlinkTimer_Tick(object? sender, EventArgs e)
        {
            _blinkTimer.Stop();

            if (!_isRunning)
                return;

            PerformBlink();

            if (Random.Shared.NextDouble() < 0.15)
            {
                _doubleBlinkTimer.Start();
            }

            ScheduleNextBlink();
        }

        private void DoubleBlinkTimer_Tick(
            object? sender,
            EventArgs e)
        {
            _doubleBlinkTimer.Stop();

            if (_isRunning)
                PerformBlink();
        }

        private void PerformBlink()
        {
            BlinkEye(_leftEye, _leftClosedEye, 0);
            BlinkEye(_rightEye, _rightClosedEye, 12);
        }

        private static void BlinkEye(
            FrameworkElement openEye,
            FrameworkElement closedEye,
            int delayMilliseconds)
        {
            var openAnimation = CreateBlinkAnimation(
                1.0, 0.04, 0.04, 1.0);

            var closedAnimation = CreateBlinkAnimation(
                0.0, 0.96, 0.96, 0.0);

            openAnimation.BeginTime =
                TimeSpan.FromMilliseconds(delayMilliseconds);

            closedAnimation.BeginTime =
                TimeSpan.FromMilliseconds(delayMilliseconds);

            openEye.BeginAnimation(
                UIElement.OpacityProperty,
                openAnimation,
                HandoffBehavior.SnapshotAndReplace);

            closedEye.BeginAnimation(
                UIElement.OpacityProperty,
                closedAnimation,
                HandoffBehavior.SnapshotAndReplace);
        }

        private static DoubleAnimationUsingKeyFrames CreateBlinkAnimation(
            double start,
            double closing,
            double hold,
            double ending)
        {
            var animation = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromMilliseconds(170),
                FillBehavior = FillBehavior.Stop
            };

            animation.KeyFrames.Add(
                new EasingDoubleKeyFrame(
                    start,
                    KeyTime.FromPercent(0)));

            animation.KeyFrames.Add(
                new EasingDoubleKeyFrame(
                    closing,
                    KeyTime.FromPercent(0.42))
                {
                    EasingFunction = new CubicEase
                    {
                        EasingMode = EasingMode.EaseIn
                    }
                });

            animation.KeyFrames.Add(
                new EasingDoubleKeyFrame(
                    hold,
                    KeyTime.FromPercent(0.52)));

            animation.KeyFrames.Add(
                new EasingDoubleKeyFrame(
                    ending,
                    KeyTime.FromPercent(1.0))
                {
                    EasingFunction = new CubicEase
                    {
                        EasingMode = EasingMode.EaseOut
                    }
                });

            return animation;
        }

        private void StartBreathingGlow()
        {
            var animation = new DoubleAnimation
            {
                From = 0.18,
                To = 0.55,
                Duration = TimeSpan.FromSeconds(1.5),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase
                {
                    EasingMode = EasingMode.EaseInOut
                }
            };

            _glowEffect.BeginAnimation(
                DropShadowEffect.OpacityProperty,
                animation,
                HandoffBehavior.SnapshotAndReplace);
        }

        private void StopEyeAnimations()
        {
            _leftEye.BeginAnimation(UIElement.OpacityProperty, null);
            _rightEye.BeginAnimation(UIElement.OpacityProperty, null);

            _leftClosedEye.BeginAnimation(UIElement.OpacityProperty, null);
            _rightClosedEye.BeginAnimation(UIElement.OpacityProperty, null);
        }

        private void ResetEyes()
        {
            StopEyeAnimations();

            _leftEye.Opacity = 1;
            _rightEye.Opacity = 1;

            _leftClosedEye.Opacity = 0;
            _rightClosedEye.Opacity = 0;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            Stop();

            _blinkTimer.Tick -= BlinkTimer_Tick;
            _doubleBlinkTimer.Tick -= DoubleBlinkTimer_Tick;

            _glowHost.Effect = null;

            _disposed = true;
        }
    }
}