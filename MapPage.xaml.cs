using Microsoft.Maui.Controls.Shapes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Reflection;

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

    private List<View> shapedPoints = new List<View>();

    private List<View> drawnLinks = new List<View>();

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

        foreach (int[] p in map.allFloors[currentFloor].points) {
            foreach(int val in p) {
                DataLabel.Text += $"{val}, ";
            }
            DataLabel.Text += "\n";
        }
        DrawLinks(map.allFloors[currentFloor]);
    }

    private void DrawLinks(FloorData floor) {
        for (int i = 0; i < floor.points.Length; i++)
        {
            int startX = floor.points[i][0];
            int startY = floor.points[i][1];

            Image tester = new Image
            {
                Source="img_persona.png",
                WidthRequest = 16,
                HeightRequest = 16
            };

            _main.Children.Add(tester);
            drawnLinks.Add(tester);
            shapedPoints.Add(tester);

            tester.TranslationX = -startX;
            tester.TranslationY = -startY;
        }
        for (int i = 0; i < shapedPoints.Count; i++) {
            for (int j = 0; j < floor.links[i].Length; j++) {
                int target = floor.links[i][j];

                double startX = shapedPoints[i].Bounds.X + (shapedPoints[i].Width / 2);
                double startY = shapedPoints[i].Bounds.Y + (shapedPoints[i].Height / 2);

                double endX = shapedPoints[target].Bounds.X + (shapedPoints[target].Width / 2);
                double endY = shapedPoints[target].Bounds.Y + (shapedPoints[target].Height / 2);

                Line linkLine = new Line()
                {
                    Stroke = Color.FromArgb("#D7F77C"),
                    StrokeThickness = 16,
                    X1 = startX,
                    Y1 = startY,
                    X2 = endX,
                    Y2 = endY
                };

                _main.Children.Insert(0, linkLine);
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
        Persona.RotateToAsync(-heading, 100);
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
        foreach(View v in drawnLinks) {
            v.TranslateToAsync(
                v.TranslationX - (deltaX * 30f),
                v.TranslationY - (deltaY * 30f)
            );
        }
    }
}