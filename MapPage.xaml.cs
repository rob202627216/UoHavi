using Microsoft.Maui.Controls.Shapes;
using Newtonsoft.Json;

namespace UoHavi;

public partial class MapPage : ContentPage
{
    private int currentFloor = 0;
    private int currentPoint = 0;
    private int[] currentLinks;
    private int destinationFloor = 0;
    private int destinationPoint = 1;
    private float THRESHOLD = 1.1f;

	public MapPage(string targetMap, int startPoint, int startFloor) {
		InitializeComponent();

        MapBack.Source = $"img_{targetMap}_floor{startFloor}";
        currentPoint = startPoint;
        currentFloor = startFloor;

        LoadMapData(targetMap);

        if (currentFloor != destinationFloor) {
            Pin.IsVisible = false;
        }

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

    private void LoadMapData(string mapName)
    {
        //using (StreamReader r = new StreamReader($"maps/{mapName}_data.json"))
        //{
        //    string json = r.ReadToEnd();
        //    List<Item> items = JsonConvert.DeserializeObject<List<Item>>(json);
        //}

        DataLabel.Text = File.Exists($"{Resources}/Maps/{mapName}_data.json").ToString();

        
        //using (StreamReader r = new StreamReader($"{AppDomain.CurrentDomain.BaseDirectory}/Resources/Maps/{mapName}_data.json"))
        //{
        //    string json = r.ReadToEnd();

        //    dynamic array = JsonConvert.DeserializeObject(json);

        //    DataLabel.Text = "Map data loaded!";

        //    /*foreach (var item in array)
        //    {
        //        if (item.floor != currentFloor) { continue; }
        //        if (item.points != currentPoint) { continue; }
        //        MapBack.TranslationX = item.points[currentPoint, 0];
        //        MapBack.TranslationY = item.points[currentPoint, 1];
        //    }*/
        //}
    }

    private void DrawLinks() {
        foreach(int l in currentLinks) {
            Line newL = new Line
            {
                Stroke = Color.FromArgb("#D7F77C"),
                StrokeThickness = 8,
                X1 = 0,
                Y1 = 0,
                X2 = currentLinks[256],
                Y2 = currentLinks[256]
            };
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