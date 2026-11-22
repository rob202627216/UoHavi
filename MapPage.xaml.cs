using System.Text.Json;

namespace UoHavi;

public partial class MapPage : ContentPage
{
    private int currentFloor = 0;
    private int destinationFloor = 0;
    private float THRESHOLD = 1.1f;

	public MapPage(string targetMap, float startX, float startY, int startFloor) {
		InitializeComponent();

        MapBack.Source = $"img_{targetMap}_floor{startFloor}";
        MapBack.TranslationX = startX;
        MapBack.TranslationY = startY;
        currentFloor = startFloor;

        if (currentFloor != destinationFloor) {
            Pin.IsVisible = false;
        }

        // get current points
        string[] lines = File.ReadAllLines($"Resources/Maps/{targetMap}_floor{startFloor}_points.txt");
        DataLabel.Text = lines[0];

        // start monitoring
        if (Compass.Default.IsSupported) {
            Compass.Default.ReadingChanged += CompassChanged;
            Compass.Default.Start(SensorSpeed.Game);
        }
        if (Accelerometer.Default.IsSupported) {
            Accelerometer.Default.ReadingChanged += AccelChanged;
            Accelerometer.Default.Start(SensorSpeed.Game);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Compass.Default.ReadingChanged -= CompassChanged;
        Accelerometer.Default.ReadingChanged -= AccelChanged;

        Compass.Default.Stop();
        Accelerometer.Default.Stop();
    }

    private void CompassChanged(object sender, CompassChangedEventArgs e) {
        double heading = e.Reading.HeadingMagneticNorth;
        Persona.RotateToAsync(-heading, 250);
    }
    private void AccelChanged(object sender, AccelerometerChangedEventArgs e) {
        var data = e.Reading.Acceleration;
        double magnitude = Math.Sqrt(
            data.X * data.X +
            data.Y * data.Y +
            data.Z * data.Z
            );
        if (magnitude < THRESHOLD) { return; } // only move if over threshold
        double personaRadians = Persona.Rotation * (Math.PI / 180.0);
        double deltaX = magnitude * Math.Sin(personaRadians);
        double deltaY = -magnitude * Math.Cos(personaRadians);

        MapBack.TranslateToAsync(
            MapBack.TranslationX - (deltaX * 30f),
            MapBack.TranslationY - (deltaY * 30f),
            250);
    }
}