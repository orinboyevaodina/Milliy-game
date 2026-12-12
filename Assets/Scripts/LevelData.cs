using System;

[Serializable]
public class LabelPos { public float x; public float y; }

[Serializable]
public class RegionData
{
    public string sprite;
    public int target;
    public int font;
    public LabelPos[] labels;
}

[Serializable]
public class LevelData
{
    public string title;
    public int width;
    public int height;
    public string unpainted;
    public string[] palette;
    public RegionData[] regions;
}