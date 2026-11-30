using Microsoft.Maui.Controls.Shapes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UoHavi;

public class MyMapData {
    public List<FloorData> allFloors = new List<FloorData>();
}
public class FloorData {
    public string floor { get; set; }
    public int[][] points { get; set; }
    public int[][] links { get; set; }
}

public partial class MapPage : ContentPage
{
    private int currentFloor = 0;
    private int currentPoint = 0;
    private int destinationFloor = 0;
    private int destinationPoint = 1;
    private float THRESHOLD = 1.1f;

    private List<Line> drawnLinks = new List<Line>();

    private MyMapData map;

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

    private async void LoadMapData(string mapName)
    {
        using Stream fileStream = await FileSystem.Current.OpenAppPackageFileAsync($"Maps/{mapName}_data.json");
        using StreamReader r = new StreamReader(fileStream);

        string content = await r.ReadToEndAsync();
        map = JsonConvert.DeserializeObject<MyMapData>(content);

        Persona.TranslationX = map.allFloors[currentFloor].points[currentPoint][0];
        Persona.TranslationX = map.allFloors[currentFloor].points[currentPoint][1];

        DrawLinks(map.allFloors[currentFloor]);
    }

    private void DrawLinks(FloorData floor) {
        for (int i = 0; i < floor.points.Length; i++)
        {
            for (int j = 0; j < floor.links[i].Length; j++)
            {
                int startX = floor.points[i][0];
                int startY = floor.points[i][1];
                int endX = floor.points[floor.links[i][j]][0];
                int endY = floor.points[floor.links[i][j]][1];

                Line linkLine = new Line();
                linkLine.Stroke = Color.FromArgb("#D7F77C");
                linkLine.StrokeThickness = 4f;
                linkLine.X1 = startX;
                linkLine.Y1 = startY;
                linkLine.X2 = endX;
                linkLine.Y2 = endY;
                _main.Children.Add(linkLine);
                drawnLinks.Add(linkLine);
            }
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
        foreach(Line l in drawnLinks) {
            l.TranslateToAsync(
                l.TranslationX - (deltaX * 30f),
                l.TranslationY - (deltaY * 30f)
            );
        }
    }
}