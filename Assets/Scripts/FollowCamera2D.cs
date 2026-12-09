using UnityEngine;
using Unity.Mathematics;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Camera), typeof(Follow2D))]
public class FollowCamera2D : MonoBehaviour
{
    [SerializeField] private Tilemap boundingTileMap;

    private Camera viewCamera;
    private Follow2D follow2D;

	private void Awake()
	{
		viewCamera = GetComponent<Camera>();
        follow2D = GetComponent<Follow2D>();
	}
	void Start()
    {
        if (boundingTileMap)
        {
            boundingTileMap.CompressBounds();
            CalculateBounds();
        }
    }

    private void CalculateBounds()
    {
        if (!boundingTileMap) return;

        float halfHeight = viewCamera.orthographicSize;
        float halfWidth = halfHeight * viewCamera.aspect;

        Bounds bounds = boundingTileMap.localBounds;

        Vector3 worldMin = boundingTileMap.transform.TransformPoint(bounds.min);
		Vector3 worldMax = boundingTileMap.transform.TransformPoint(bounds.max);

        follow2D.LeftBound = worldMin.x + halfWidth;
        follow2D.RightBound = worldMax.x - halfWidth;

        follow2D.BottomBound = worldMin.y + halfHeight;
        follow2D.TopBound = worldMax.y - halfHeight;

        //If the level is too narrow horizontally, center the camera
        if (follow2D.LeftBound > follow2D.RightBound)
        {
            float center = (worldMin.x + worldMax.x) * 0.5f;

            follow2D.LeftBound = center;
            follow2D.RightBound = center;
        }

		//If the level is too narrow vertically, center the camera
		if (follow2D.BottomBound > follow2D.TopBound)
		{
			float center = (worldMin.y + worldMax.y) * 0.5f;

			follow2D.BottomBound = center;
			follow2D.TopBound = center;
		}
	}

    // Update is called once per frame
    void Update()
    {
        
    }
}
