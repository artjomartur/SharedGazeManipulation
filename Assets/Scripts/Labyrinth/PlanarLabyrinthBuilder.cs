using System.Collections.Generic;
using UnityEngine;

namespace SharedGazeLabyrinth.Labyrinth
{
    public class PlanarLabyrinthBuilder : MonoBehaviour
    {
        [Header("Labyrinth Dimensions (VR Tabletop Scale in Meters)")]
        [SerializeField] private int width = 9;
        [SerializeField] private int height = 9;
        [SerializeField] private float cellSize = 0.12f;
        [SerializeField] private float wallHeight = 0.055f;
        [SerializeField] private float wallThickness = 0.014f;

        [Header("Colors")]
        [SerializeField] private Color floorColor = new Color(0.14f, 0.16f, 0.20f, 1f);
        [SerializeField] private Color wallColor = new Color(0.76f, 0.80f, 0.88f, 1f);
        [SerializeField] private Color startColor = new Color(0.20f, 0.78f, 0.55f, 1f);
        [SerializeField] private Color goalColor = new Color(0.95f, 0.72f, 0.22f, 1f);

        private readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private Material floorMat;
        private Material wallMat;
        private Material startMat;
        private Material goalMat;

        public MazeData CurrentMaze { get; private set; }
        public GameObject GoalObject { get; private set; }

        public MazeData BuildMaze(int seed)
        {
            ClearLabyrinth();
            EnsureMaterials();

            CurrentMaze = MazeGenerator.Generate(width, height, cellSize, seed);

            CreateFloor();
            CreateWalls();
            CreateStartMarker();
            CreateGoalMarker();

            return CurrentMaze;
        }

        public void ClearLabyrinth()
        {
            for (int i = 0; i < spawnedObjects.Count; i++)
            {
                if (spawnedObjects[i] != null)
                {
                    if (Application.isPlaying)
                        Destroy(spawnedObjects[i]);
                    else
                        DestroyImmediate(spawnedObjects[i]);
                }
            }
            spawnedObjects.Clear();
            GoalObject = null;
        }

        private void EnsureMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (floorMat == null)
            {
                floorMat = new Material(shader) { color = floorColor };
            }
            if (wallMat == null)
            {
                wallMat = new Material(shader) { color = wallColor };
            }
            if (startMat == null)
            {
                startMat = new Material(shader) { color = startColor };
            }
            if (goalMat == null)
            {
                goalMat = new Material(shader) { color = goalColor };
            }
        }

        private void CreateFloor()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "LabyrinthFloor";
            floor.transform.SetParent(transform, false);
            float totalW = CurrentMaze.Width * CurrentMaze.CellSize + wallThickness;
            float totalH = CurrentMaze.Height * CurrentMaze.CellSize + wallThickness;
            floor.transform.localScale = new Vector3(totalW, 0.02f, totalH);
            floor.transform.localPosition = new Vector3(0f, -0.01f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;
            spawnedObjects.Add(floor);
        }

        private void CreateWalls()
        {
            int w = CurrentMaze.Width;
            int h = CurrentMaze.Height;
            float cs = CurrentMaze.CellSize;

            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Vector3 center = CurrentMaze.CellToWorld(new Vector2Int(x, y), wallHeight * 0.5f);

                    // Always build South/West outer boundary walls, plus North/East walls for every cell
                    if (y == 0 && CurrentMaze.HasWall(x, y, WallFlags.South))
                    {
                        SpawnWallSegment(center + new Vector3(0f, 0f, -cs * 0.5f), new Vector3(cs + wallThickness, wallHeight, wallThickness));
                    }
                    if (x == 0 && CurrentMaze.HasWall(x, y, WallFlags.West))
                    {
                        SpawnWallSegment(center + new Vector3(-cs * 0.5f, 0f, 0f), new Vector3(wallThickness, wallHeight, cs + wallThickness));
                    }
                    if (CurrentMaze.HasWall(x, y, WallFlags.North))
                    {
                        SpawnWallSegment(center + new Vector3(0f, 0f, cs * 0.5f), new Vector3(cs + wallThickness, wallHeight, wallThickness));
                    }
                    if (CurrentMaze.HasWall(x, y, WallFlags.East))
                    {
                        SpawnWallSegment(center + new Vector3(cs * 0.5f, 0f, 0f), new Vector3(wallThickness, wallHeight, cs + wallThickness));
                    }
                }
            }
        }

        private void SpawnWallSegment(Vector3 localPos, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "MazeWall";
            wall.tag = "Untagged";
            wall.transform.SetParent(transform, false);
            wall.transform.localPosition = localPos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = wallMat;
            spawnedObjects.Add(wall);
        }

        private void CreateStartMarker()
        {
            var startPad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            startPad.name = "StartPad";
            startPad.transform.SetParent(transform, false);
            startPad.transform.localPosition = CurrentMaze.CellToWorld(CurrentMaze.StartCell, 0.004f);
            startPad.transform.localScale = new Vector3(cellSize * 0.55f, 0.004f, cellSize * 0.55f);
            DestroyCollider(startPad);
            startPad.GetComponent<Renderer>().sharedMaterial = startMat;
            spawnedObjects.Add(startPad);
        }

        private void CreateGoalMarker()
        {
            var goalPad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            goalPad.name = "GoalZone";
            goalPad.transform.SetParent(transform, false);
            goalPad.transform.localPosition = CurrentMaze.CellToWorld(CurrentMaze.GoalCell, 0.018f);
            goalPad.transform.localScale = new Vector3(cellSize * 0.6f, 0.018f, cellSize * 0.6f);

            var col = goalPad.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            goalPad.GetComponent<Renderer>().sharedMaterial = goalMat;
            GoalObject = goalPad;
            spawnedObjects.Add(goalPad);
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Destroy(col);
                else
                    DestroyImmediate(col);
            }
        }
    }
}
