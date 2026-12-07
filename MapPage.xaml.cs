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
    public int[] safeLinks { get; set; }
    public int[] upDowns { get; set; }
}

public partial class MapPage : ContentPage
{
    private List<int> reguPath = new List<int>();
    private List<int> safePath = new List<int>();
    private int currentFloor = 0;
    private int currentPoint = 0;
    private int destinationFloor = 0;
    private int destinationPoint = 1;
    private float THRESHOLD = 1.1f;
    bool usingSafeMode = false; // accessibility paths

    Color pathColour = Color.FromArgb("#D7F77C"); // normal path colour
    Color safePathColour = Color.FromArgb("#3859FF"); // colour for accessibility paths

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

    private async void OnSafeButtonClick(object? sender, EventArgs e)
    {
        usingSafeMode = !usingSafeMode;
        if (usingSafeMode) {
            SafeModeButton.Source = "img_safe_button_on";
        }
        else {
            SafeModeButton.Source = "img_safe_button_off";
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

    private void MapOutPath(FloorData floor) {
        // 
    }

    private void DrawLinks(FloorData floor) {
        for (int i = 0; i < floor.points.Length; i++)
        {
            double startX = floor.points[i][0] * -1;
            double startY = floor.points[i][1] * -1;

            Image tester = new Image
            {
                Source="img_persona.png",
                WidthRequest = 16,
                HeightRequest = 16
            };

            _main.Children.Add(tester);
            drawnLinks.Add(tester);

            tester.TranslationX = startX;
            tester.TranslationY = startY;

            for (int j = 0; j < floor.links[i].Length; j++) {
                int target = floor.links[i][j];

                double endX = floor.points[target][0] * -1;
                double endY = floor.points[target][1] * -1;

                Line linkLine = new Line()
                {
                    Stroke = Color.FromArgb("#D7F77C"),
                    StrokeThickness = 8,
                    X1 = startX + 750,
                    Y1 = startY + 750,
                    X2 = endX + 750,
                    Y2 = endY + 750
                };
                linkLine.TranslationX -= 530;
                linkLine.TranslationY -= 330;

                linkLine.HorizontalOptions = LayoutOptions.Start;
                linkLine.VerticalOptions = LayoutOptions.Start;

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