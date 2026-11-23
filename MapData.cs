namespace MapData
{
    public class Map
    {
        public string MapName { get; set; }
        public int[][] Points { get; set; }
        public int[][] Links { get; set; }
    }

    public class temp_map_floor0 : Map
    {
        public string MapName = "temp_map_floor0";
        public int[][] Points = { [0, 680], [480, 310], [486, 680] };
        public int[][] Links = { [1], [0, 2], [1] };
    }

    public class temp_map_floor1 : Map
    {
        public string MapName = "temp_map_floor1";
        public int[][] Points = { [0, 0], [0, 680], [486, 0], [486, 680] };
        public int[][] Links = { [1, 2], [0], [0, 3], [2] };
    }
}