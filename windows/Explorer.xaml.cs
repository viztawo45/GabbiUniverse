using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace GabbiUniverse;

public partial class Explorer : Window
{
    private const double ThemeSeconds = 5 * 60;
    private const double FadeSeconds = 1.1;
    private const double DanceSeconds = 2.6;
    private const double FaceSeconds = 4;
    private readonly World[] worlds = World.Load();
    private readonly XboxController pad = new();
    private readonly SpaceAudio audio = new();
    private readonly CrewFlight crew = new();
    private readonly Stopwatch clock = new();
    private readonly DispatcherTimer controllerTimer = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly PlanetScene scene;
    private readonly TranslateTransform worldSlide = new();
    private readonly ScaleTransform zoomScale = new(1, 1);
    private readonly HashSet<Key> rotationKeys = new();

    private int index;
    private Theme theme;
    private Theme previousTheme;
    private Theme nextTheme;
    private double secondsInTheme;
    private double themeFade = FadeSeconds;
    private double navigationAge = 1;
    private int navigationDirection;
    private double faceAge;
    private double danceAge = DanceSeconds;
    private double heading;
    private double tilt;
    private double pixelScale;
    private double lastFrame;
    private double playTime;
    private double zoom;
    private Expression face;
    private bool overview;
    private bool controllerConnected;
    private bool controllerWasActive;
    private double stickX;
    private double stickY;
    private bool fullScreen;
    private WindowState previousWindowState;

    public Explorer()
    {
        InitializeComponent();
        scene = new PlanetScene(View);
        SolarSystem.SetWorlds(worlds);
        View.RenderTransform = zoomScale;
        View.RenderTransformOrigin = new Point(.5, .5);
        Stage.RenderTransform = worldSlide;
        Stage.SizeChanged += (_, _) => pixelScale = scene.Fit(Stage.ActualWidth, Stage.ActualHeight);
        SizeChanged += (_, _) => UpdateControllerStatus();
        Activated += (_, _) => lastFrame = clock.Elapsed.TotalSeconds;
        Deactivated += (_, _) =>
        {
            rotationKeys.Clear();
            controllerWasActive = false;
        };

        foreach (var world in worlds)
            Stops.Children.Add(new Border { CornerRadius = new CornerRadius(3), Height = 5, Margin = new Thickness(3, 0, 3, 0) });

        ShowWorld();
        controllerTimer.Tick += (_, _) => PollController();
        Loaded += (_, _) =>
        {
            audio.Start();
            audio.Narrate(worlds[index]);
            clock.Start();
            controllerTimer.Start();
            CompositionTarget.Rendering += Render;
        };
        Closed += (_, _) =>
        {
            controllerTimer.Stop();
            CompositionTarget.Rendering -= Render;
            audio.Dispose();
        };
    }

    private void Render(object? sender, EventArgs e)
    {
        var now = clock.Elapsed.TotalSeconds;
        var elapsed = now - lastFrame;
        lastFrame = now;

        if (!CanPlay)
            return;

        AdvanceScene(elapsed);
    }

    private void AdvanceScene(double elapsed)
    {
        secondsInTheme += elapsed;
        playTime += elapsed;
        if (secondsInTheme >= ThemeSeconds)
            ChangeTheme();

        var rotationElapsed = Math.Min(.25, elapsed);
        AnimateTheme(elapsed);
        var x = stickX + KeyDirection(Key.D, Key.A);
        var y = stickY + KeyDirection(Key.W, Key.S);
        heading = (heading + (Math.Clamp(x, -1, 1) * 107 + 4.25) * rotationElapsed) % 360;
        tilt = Math.Clamp(tilt - Math.Clamp(y, -1, 1) * 87 * rotationElapsed, -75, 75);

        navigationAge = Math.Min(1, navigationAge + elapsed / .34);
        worldSlide.X = overview ? 0 : navigationDirection * 42 * Math.Pow(1 - navigationAge, 3);
        faceAge += elapsed;
        if (faceAge >= FaceSeconds)
        {
            var steps = (int)(faceAge / FaceSeconds);
            face = (Expression)(((int)face + steps) % 4);
            faceAge %= FaceSeconds;
        }
        danceAge = Math.Min(DanceSeconds, danceAge + elapsed);
        var dancing = danceAge < DanceSeconds;
        var envelope = dancing ? Math.Sin(Math.PI * danceAge / DanceSeconds) : 0;
        var roll = 17 * Math.Sin(danceAge * 7.2) * envelope;
        var rise = .24 * (1 - Math.Cos(danceAge * 13)) * .5 * envelope;
        scene.Pose(heading, tilt, roll, rise);

        zoom = Math.Clamp(zoom + (overview ? 1 : -1) * elapsed / .32, 0, 1);
        var mix = zoom * zoom * (3 - 2 * zoom);
        var scale = 1 - mix * .72;
        zoomScale.ScaleX = zoomScale.ScaleY = scale;
        View.Opacity = Overlay.Opacity = 1 - mix;
        View.Visibility = Overlay.Visibility = zoom == 1 ? Visibility.Hidden : Visibility.Visible;
        SolarSystem.Visibility = zoom == 0 ? Visibility.Hidden : Visibility.Visible;
        SolarSystem.Opacity = mix;

        var world = worlds[index];
        var bodyRadius = pixelScale * world.Size;
        var danceTime = dancing ? danceAge : 0;
        Overlay.Pose(bodyRadius * scale, world.Shape, face, theme, roll, rise * pixelScale * scale, danceTime);
        if (zoom > 0)
            SolarSystem.Pose(index, theme, face, roll, rise, danceTime);

        crew.Advance(playTime);
        Astronauts.Pose(crew, playTime);
        var target = new Point(Stage.ActualWidth / 2 + worldSlide.X, Stage.ActualHeight / 2 - rise * pixelScale);
        if (zoom > 0)
        {
            var marker = SolarSystem.Marker(index);
            target += (marker.Center - new Vector(0, rise * marker.Radius) - target) * mix;
            bodyRadius += (marker.Radius - bodyRadius) * mix;
        }
        Rocket.Pose(crew, playTime, true, target, bodyRadius);
    }

    private bool CanPlay => IsActive && WindowState != WindowState.Minimized;

    private void PollController()
    {
        var active = CanPlay;
        var (connected, buttons, x, y) = pad.Poll(active && controllerWasActive);
        controllerWasActive = active;
        if (connected != controllerConnected)
        {
            controllerConnected = connected;
            UpdateControllerStatus();
        }
        (stickX, stickY) = (x, y);
        if (!active)
            return;

        if ((buttons & PadButtons.A) != 0)
            Move(1);
        else if ((buttons & PadButtons.B) != 0)
            Move(-1);
        if ((buttons & PadButtons.X) != 0)
            ChangeFace();
        if ((buttons & PadButtons.Y) != 0)
            Dance();
        if ((buttons & (PadButtons.LeftShoulder | PadButtons.RightShoulder)) != 0)
            ToggleZoom();
    }

    private int KeyDirection(Key positive, Key negative) =>
        (rotationKeys.Contains(positive) ? 1 : 0) - (rotationKeys.Contains(negative) ? 1 : 0);

    private void UpdateControllerStatus() =>
        ControllerStatus.Visibility = controllerConnected && ActualWidth >= 850 ? Visibility.Visible : Visibility.Collapsed;

    private void Move(int direction) => Visit((index + direction + worlds.Length) % worlds.Length, direction);

    private void Visit(int next, int direction)
    {
        if (index == next)
            return;
        index = next;
        heading = 0;
        tilt = 0;
        danceAge = DanceSeconds;
        navigationDirection = direction;
        navigationAge = 0;
        ShowWorld();
        audio.Narrate(worlds[index]);
    }

    private void ShowWorld()
    {
        var world = worlds[index];
        scene.Show(world, index, theme);
        WorldName.Text = world.Name;
        WorldKind.Text = world.Kind;
        WorldFact.Text = world.Fact;
        var selected = Starfield.Brush(PlanetTexture.Blend(world.Tint(2), Colors.White, .22));
        var inactive = Starfield.Brush(Color.FromRgb(84, 93, 132));
        for (var i = 0; i < worlds.Length; i++)
        {
            var stop = (Border)Stops.Children[i];
            stop.Width = i == index ? 18 : 5;
            stop.Background = i == index ? selected : inactive;
        }
    }

    private void ChangeFace()
    {
        face = face == Expression.Sleepy ? Expression.Smile : face + 1;
        faceAge = 0;
    }

    private void Dance() => danceAge = 0;

    private void ChangeTheme()
    {
        if (themeFade < FadeSeconds)
            return;
        secondsInTheme = 0;
        previousTheme = theme;
        nextTheme = (Theme)(((int)theme + 1) % Enum.GetValues<Theme>().Length);
        themeFade = 0;
    }

    private void AnimateTheme(double dt)
    {
        if (themeFade >= FadeSeconds)
            return;
        themeFade = Math.Min(FadeSeconds, themeFade + dt);
        var t = themeFade / FadeSeconds;
        var blend = t * t * (3 - 2 * t);
        Sky.SetTheme(previousTheme, nextTheme, blend);
        Stage.Opacity = 1 - .77 * Math.Sin(t * Math.PI);
        if (t >= .5 && theme != nextTheme)
        {
            theme = nextTheme;
            ThemeName.Text = theme.ToString();
            var light = theme != Theme.Realistic;
            GameTitle.Foreground = WorldName.Foreground = Starfield.Brush(light ? Color.FromRgb(30, 39, 65) : Color.FromRgb(247, 247, 255));
            WorldKind.Foreground = WorldFact.Foreground = ControllerStatus.Foreground = Starfield.Brush(light
                ? Color.FromRgb(55, 63, 89) : Color.FromRgb(198, 204, 232));
            ShowWorld();
        }
    }

    private void ToggleMute()
    {
        var muted = audio.ToggleMute();
        SoundIcon.Text = muted ? "\uE74F" : "\uE995";
        MuteButton.ToolTip = muted ? "Turn sound on (M)" : "Mute sound (M)";
        AutomationProperties.SetName(MuteButton, muted ? "Turn sound on" : "Mute sound");
        if (!muted)
            audio.Narrate(worlds[index]);
    }

    private void ToggleFullScreen()
    {
        if (fullScreen)
        {
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowState = previousWindowState;
        }
        else
        {
            previousWindowState = WindowState;
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
        }
        fullScreen = !fullScreen;
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.W or Key.A or Key.S or Key.D)
        {
            rotationKeys.Add(e.Key);
            e.Handled = true;
            return;
        }
        if (e.IsRepeat)
            return;
        switch (e.Key)
        {
            case Key.Right: Move(1); break;
            case Key.Left: Move(-1); break;
            case Key.X: ChangeFace(); break;
            case Key.Y: Dance(); break;
            case Key.Z: ToggleZoom(); break;
            case Key.T: ChangeTheme(); break;
            case Key.M: ToggleMute(); break;
            case Key.F11: ToggleFullScreen(); break;
            case Key.Escape when fullScreen: ToggleFullScreen(); break;
            default: return;
        }
        e.Handled = true;
    }

    private void OnKeyUp(object sender, KeyEventArgs e) => rotationKeys.Remove(e.Key);
    private void ToggleZoom()
    {
        overview = !overview;
        var action = overview ? "Zoom in to selected world" : "Zoom out to solar system";
        ZoomLabel.Text = overview ? "Zoom in" : "Solar system";
        ZoomButton.ToolTip = $"{action} (LB, RB, or Z)";
        AutomationProperties.SetName(ZoomButton, action);
    }

    private void SelectWorld(object sender, MouseButtonEventArgs e)
    {
        if (!overview)
            return;
        var selected = SolarSystem.HitWorld(e.GetPosition(SolarSystem));
        if (selected >= 0)
            Visit(selected, 0);
    }

    private void ZoomClick(object sender, RoutedEventArgs e) => ToggleZoom();
    private void NextClick(object sender, RoutedEventArgs e) => Move(1);
    private void PreviousClick(object sender, RoutedEventArgs e) => Move(-1);
    private void FaceClick(object sender, RoutedEventArgs e) => ChangeFace();
    private void DanceClick(object sender, RoutedEventArgs e) => Dance();
    private void ThemeClick(object sender, RoutedEventArgs e) => ChangeTheme();
    private void MuteClick(object sender, RoutedEventArgs e) => ToggleMute();
}

