using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Diagnostics;
using KageDock.Modules;
namespace KageDock.Views

{
    public partial class DockWindow
    {
        private async void SectionsButton_Click(object sender, RoutedEventArgs e)
        {
            CancelCollapseTimer();

            if (!_expanded)
            {
                _dockContentAnimationController?.MoveNavIndicator(0);
                ExpandDock();
                return;
            }

            if ((_targetView ?? _currentView ?? DockView.MyApps) == DockView.MyApps)
                return;

            _dockContentAnimationController?.MoveNavIndicator(0);

            await _dockContentAnimationController!.TransitionPageContentAsync(() =>
            {
                var myAppsModule = _contentHost.Activate("myapps");

                AddAppsContent.Children.Clear();
                AddAppsContent.Children.Add(myAppsModule.View);

                AddAppsContent.Visibility = Visibility.Visible;
                AddAppsContent.IsHitTestVisible = true;

                TitleText.Text = string.IsNullOrWhiteSpace(_config.LauncherTitle)
                    ? "Apps"
                    : _config.LauncherTitle;

                MorphDockToView(DockView.MyApps);
            });
        }


        private async void TimerButton_Click(object sender, RoutedEventArgs e)
        {
            CancelCollapseTimer();

            if (!_expanded)
            {
                _dockContentAnimationController?.MoveNavIndicator(2);
                ExpandDock();
                return;
            }

            if ((_targetView ?? _currentView ?? DockView.MyApps) == DockView.Timer)
                return;

            _dockContentAnimationController?.MoveNavIndicator(2);

            await _dockContentAnimationController!.TransitionPageContentAsync(() =>
            {
                var timerModule = _contentHost.Activate("timer");

                AddAppsContent.Children.Clear();
                AddAppsContent.Children.Add(timerModule.View);

                AddAppsContent.Visibility = Visibility.Visible;
                AddAppsContent.IsHitTestVisible = true;

                TitleText.Text = "Timer";

                MorphDockToView(DockView.Timer);
            });
        }

        private async void MusicButton_Click(object sender, RoutedEventArgs e)
        {
            CancelCollapseTimer();

            if (!_expanded)
            {
                _dockContentAnimationController?.MoveNavIndicator(1);
                ExpandDock();
                return;
            }

            if ((_targetView ?? _currentView ?? DockView.MyApps) == DockView.Music)
                return;

            _dockContentAnimationController?.MoveNavIndicator(1);

            await _dockContentAnimationController!.TransitionPageContentAsync(() =>
            {
                var musicModule = (MusicModule)_contentHost.Activate("music");

                AddAppsContent.Children.Clear();
                AddAppsContent.Children.Add(musicModule.View);

                AddAppsContent.Visibility = Visibility.Visible;
                AddAppsContent.IsHitTestVisible = true;

                TitleText.Text = "Music";

                MorphDockToView(DockView.Music);
            });
        }
        private async void AddAppsButton_Click(object sender, RoutedEventArgs e)
        {
            CancelCollapseTimer();

            if (_addAppsView != null && AddAppsContent.Children.Contains(_addAppsView))
                return;

            bool wasExpanded = _expanded;

            if (!wasExpanded)
                ExpandDock();

            // Shared action for returning to My Apps.
            // TransitionPageContentAsync handles the incoming animation.
            Action restoreMyApps = () =>
            {
                AddAppsContent.Children.Clear();

                var myAppsModule = _contentHost.Activate("myapps");
                AddAppsContent.Children.Add(myAppsModule.View);

                AddAppsContent.Visibility = Visibility.Visible;
                AddAppsContent.IsHitTestVisible = true;

                TitleText.Text = string.IsNullOrWhiteSpace(_config.LauncherTitle)
                    ? "Apps" : _config.LauncherTitle;

                _dockContentAnimationController?.MoveNavIndicator(0);
                MorphDockToView(DockView.MyApps);
            };

            if (_addAppsView == null)
            {
                _addAppsView = new AddAppsWindow(_addAppsSession!);

                _addAppsView.BackRequested += async () =>
                {
                    if (_dockContentAnimationController == null)
                    {
                        restoreMyApps();
                        return;
                    }

                    await _dockContentAnimationController
                        .TransitionPageContentAsync(restoreMyApps);
                };

                _addAppsView.Finished += async () =>
                {
                    var picker = _addAppsView;
                    if (picker == null) return;

                    if (picker.IsCreatingNewSection)
                        _shortcutCoordinator!.AddAppsToNewSection(
                            picker.SelectedApps, picker.SelectedCategory);
                    else
                        _shortcutCoordinator!.AddApps(
                            picker.SelectedApps, picker.SelectedCategory);

                    var newlyAddedApps =
                        _shortcutCoordinator!.GetNewlyAddedApps(picker.SelectedApps);

                    _shortcutCoordinator.Save();

                    if (_contentHost.Prepare("myapps") is MyAppsModule myAppsModule)
                    {
                        myAppsModule.HighlightNewApps(newlyAddedApps);
                        myAppsModule.Refresh();
                    }

                    picker.CompleteAdding();

                    if (_dockContentAnimationController == null)
                    {
                        restoreMyApps();
                        return;
                    }

                    await _dockContentAnimationController
                        .TransitionPageContentAsync(restoreMyApps);
                };
            }

            _addAppsView.RefreshDestinationSections();

            Action showAddApps = () =>
            {
                _contentHost.DeactivateActive();

                AddAppsContent.Children.Clear();
                AddAppsContent.Children.Add(_addAppsView);

                AddAppsContent.Visibility = Visibility.Visible;
                AddAppsContent.IsHitTestVisible = true;

                TitleText.Text = "Add Apps";

                _dockContentAnimationController?.HideNavIndicator();

                MorphDockToView(DockView.AddApps);
            };

            if (wasExpanded && _dockContentAnimationController != null)
            {
                await _dockContentAnimationController
                    .TransitionPageContentAsync(showAddApps);
            }
            else
            {
                // Let the dock's own opening animation handle the entrance.
                showAddApps();
            }
        }
    }
}
