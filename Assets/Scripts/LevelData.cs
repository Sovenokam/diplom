using UnityEngine;

[System.Serializable]
public class LevelData
{
    public string sceneName;
    public string levelName;
    public string description;
    public int levelNumber;

    public LevelData(string sceneName, string levelName, string description, int levelNumber)
    {
        this.sceneName = sceneName;
        this.levelName = levelName;
        this.description = description;
        this.levelNumber = levelNumber;
    }
}

