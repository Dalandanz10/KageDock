
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace KageDock.Controllers
{
    public sealed class DockContentAnimationController
    {
        private readonly TranslateTransform _navIndicatorTransform;
        private readonly FrameworkElement _navActiveIndicator;
        private int _navIndicatorAnimationVersion;
        private readonly FrameworkElement _pageContent;
        private readonly FrameworkElement _expandedContent;
        private readonly TranslateTransform _contentSlideTransform;
        private readonly Func<bool> _isLoaded;
        private readonly Func<bool> _isExpanded;

        private int _pageTransitionVersion;
        private int _dockContentAnimationVersion;

        public DockContentAnimationController(
                TranslateTransform navIndicatorTransform,
                FrameworkElement navActiveIndicator,
                FrameworkElement pageContent,
                FrameworkElement expandedContent,
                TranslateTransform contentSlideTransform,
                Func<bool> isLoaded,
                Func<bool> isExpanded)
        {
            _navIndicatorTransform = navIndicatorTransform;
            _navActiveIndicator = navActiveIndicator;
            _pageContent = pageContent;
            _expandedContent = expandedContent;
            _contentSlideTransform = contentSlideTransform;
            _isLoaded = isLoaded;
            _isExpanded = isExpanded;
        }

        public void MoveNavIndicator(int index)
        {
            double targetX = index * 44;

            var animation = new DoubleAnimation
            {
                To = targetX,
                Duration = TimeSpan.FromMilliseconds(260),
                EasingFunction = new CubicEase
                {
                    EasingMode = EasingMode.EaseOut
                }
            };

            _navIndicatorTransform.BeginAnimation(
                TranslateTransform.XProperty,
                animation);

            // Restore the indicator if it was hidden.
            int animationVersion = ++_navIndicatorAnimationVersion;

            double currentOpacity = _navActiveIndicator.Opacity;

            _navActiveIndicator.BeginAnimation(
                UIElement.OpacityProperty, null);

            _navActiveIndicator.Opacity = currentOpacity;

            var fadeIn = new DoubleAnimation
            {
                From = currentOpacity,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(180),
                EasingFunction = new CubicEase
                {
                    EasingMode = EasingMode.EaseOut
                },
                FillBehavior = FillBehavior.Stop
            };

            fadeIn.Completed += (_, _) =>
            {
                if (animationVersion != _navIndicatorAnimationVersion)
                    return;

                _navActiveIndicator.BeginAnimation(
                    UIElement.OpacityProperty, null);

                _navActiveIndicator.Opacity = 1;
            };

            _navActiveIndicator.BeginAnimation(
                UIElement.OpacityProperty, fadeIn);
        }

        public void HideNavIndicator()
        {
            int animationVersion = ++_navIndicatorAnimationVersion;

            double currentOpacity = _navActiveIndicator.Opacity;

            _navActiveIndicator.BeginAnimation(
                UIElement.OpacityProperty, null);

            _navActiveIndicator.Opacity = currentOpacity;

            var fadeOut = new DoubleAnimation
            {
                From = currentOpacity,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(150),
                EasingFunction = new CubicEase
                {
                    EasingMode = EasingMode.EaseOut
                },
                FillBehavior = FillBehavior.Stop
            };

            fadeOut.Completed += (_, _) =>
            {
                if (animationVersion != _navIndicatorAnimationVersion)
                    return;

                _navActiveIndicator.BeginAnimation(
                    UIElement.OpacityProperty, null);

                _navActiveIndicator.Opacity = 0;
            };

            _navActiveIndicator.BeginAnimation(
                UIElement.OpacityProperty, fadeOut);
        }

        // Prepares the entire expanded content for its entrance.
        public void PrepareDockContentEntrance()
        {
            InvalidatePendingPageTransition();

            _dockContentAnimationVersion++;

            _expandedContent.BeginAnimation(
                UIElement.OpacityProperty, null);

            _contentSlideTransform.BeginAnimation(
                TranslateTransform.YProperty, null);

            _expandedContent.Opacity = 0;
            _contentSlideTransform.Y = 10;
        }

        // Animates the header and active page together.
        public void RevealDockContent()
        {
            if (!_isLoaded() || !_isExpanded())
                return;

            int animationVersion = ++_dockContentAnimationVersion;

            _expandedContent.BeginAnimation(
                UIElement.OpacityProperty, null);

            _contentSlideTransform.BeginAnimation(
                TranslateTransform.YProperty, null);

            var easing = new CubicEase
            {
                EasingMode = EasingMode.EaseOut
            };

            var fade = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(280),
                EasingFunction = easing,
                FillBehavior = FillBehavior.Stop
            };

            var slide = new DoubleAnimation
            {
                From = 10,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(280),
                EasingFunction = easing,
                FillBehavior = FillBehavior.Stop
            };

            fade.Completed += (_, _) =>
            {
                if (animationVersion != _dockContentAnimationVersion)
                    return;

                _expandedContent.BeginAnimation(
                    UIElement.OpacityProperty, null);

                _contentSlideTransform.BeginAnimation(
                    TranslateTransform.YProperty, null);

                _expandedContent.Opacity = 1;
                _contentSlideTransform.Y = 0;
            };

            _expandedContent.BeginAnimation(
                UIElement.OpacityProperty, fade);

            _contentSlideTransform.BeginAnimation(
                TranslateTransform.YProperty, slide);
        }

        // Fades and moves the entire content down during collapse.
        public void HideDockContent()
        {
            if (!_isLoaded())
                return;

            InvalidatePendingPageTransition();

            int animationVersion = ++_dockContentAnimationVersion;

            // Preserve the current animated values if entrance is interrupted.
            double currentOpacity = _expandedContent.Opacity;
            double currentY = _contentSlideTransform.Y;

            _expandedContent.BeginAnimation(
                UIElement.OpacityProperty, null);

            _contentSlideTransform.BeginAnimation(
                TranslateTransform.YProperty, null);

            _expandedContent.Opacity = currentOpacity;
            _contentSlideTransform.Y = currentY;

            var easing = new CubicEase
            {
                EasingMode = EasingMode.EaseIn
            };

            var fade = new DoubleAnimation
            {
                From = currentOpacity,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(140),
                EasingFunction = easing,
                FillBehavior = FillBehavior.Stop
            };

            var slide = new DoubleAnimation
            {
                From = currentY,
                To = 8,
                Duration = TimeSpan.FromMilliseconds(140),
                EasingFunction = easing,
                FillBehavior = FillBehavior.Stop
            };

            fade.Completed += (_, _) =>
            {
                if (animationVersion != _dockContentAnimationVersion)
                    return;

                _expandedContent.BeginAnimation(
                    UIElement.OpacityProperty, null);

                _contentSlideTransform.BeginAnimation(
                    TranslateTransform.YProperty, null);

                _expandedContent.Opacity = 0;
                _contentSlideTransform.Y = 8;
            };

            _expandedContent.BeginAnimation(
                UIElement.OpacityProperty, fade);

            _contentSlideTransform.BeginAnimation(
                TranslateTransform.YProperty, slide);
        }

        public void InvalidatePendingPageTransition()
        {
            _pageTransitionVersion++;

            _pageContent.BeginAnimation(
                UIElement.OpacityProperty, null);

            _pageContent.Opacity = 1;
        }

        // Page transitions use opacity only. No movement.

        public async Task TransitionPageContentAsync(
            Action swapContent,
            Func<Task>? waitForTransition = null)
        {
            ArgumentNullException.ThrowIfNull(swapContent);

            int transitionVersion = ++_pageTransitionVersion;

            if (!_isLoaded() || !_isExpanded())
            {
                swapContent();
                return;
            }

            // Stop any previous page animation.
            _pageContent.BeginAnimation(
                UIElement.OpacityProperty, null);

            _pageContent.Opacity = 0;

            try
            {
                // Replace the old page immediately.
                swapContent();
            }
            catch
            {
                if (transitionVersion == _pageTransitionVersion)
                    _pageContent.Opacity = 1;

                throw;
            }

            if (transitionVersion != _pageTransitionVersion ||
                !_isLoaded() ||
                !_isExpanded())
                return;

            // Start the incoming page slightly lower.
            var slideTransform = new TranslateTransform(0, 8);
            _pageContent.RenderTransform = slideTransform;

            var easing = new CubicEase
            {
                EasingMode = EasingMode.EaseOut
            };

            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(330),
                EasingFunction = easing,
                FillBehavior = FillBehavior.HoldEnd
            };

            var slideIn = new DoubleAnimation
            {
                From = 8,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(330),
                EasingFunction = easing,
                FillBehavior = FillBehavior.HoldEnd
            };

            fadeIn.Completed += (_, _) =>
            {
                if (transitionVersion != _pageTransitionVersion)
                    return;

                _pageContent.BeginAnimation(
                    UIElement.OpacityProperty, null);

                _pageContent.Opacity = 1;

                _pageContent.RenderTransform = Transform.Identity;
            };

            _pageContent.BeginAnimation(
                UIElement.OpacityProperty, fadeIn);

            slideTransform.BeginAnimation(
                TranslateTransform.YProperty, slideIn);
        }
    }
}
