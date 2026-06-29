using UnityEditor.MemoryProfiler;
using UnityEngine;

public class Terminal : MonoBehaviour
{
    [SerializeField] private GameObject PinStraightPiece;
    [SerializeField] private GameObject PinCornerPiece;


    private Terminal connection;

    public void SetConnection(Terminal to) => connection = to;

    public void ConstructPin()
    {
        // always construct pin from low to high to prevent clipping
        Vector3 start;
        Vector3 target;
        if (this.transform.position.y < connection.transform.position.y)
        {
            start = this.transform.position;
            target = connection.transform.position;
        }
        else
        {
            start = connection.transform.position;
            target = this.transform.position;
        }

        // vertical to horizontal corner point
        Vector3 corner = new Vector3(start.x, target.y, start.z);

        // center between terminals and corner to spawn pin gameobjects at
        Vector3 center1 = (corner + start) / 2;
        Vector3 center2 = (corner + target) / 2;

        // find rotation from corner to target
        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, target - corner);

        // spawn first pin component (vertical)
        GameObject upStraight = Instantiate(PinStraightPiece);
        upStraight.transform.position = center1;
        upStraight.transform.localScale = new Vector3(0.01f, Mathf.Abs(start.y - corner.y) / 2, 0.01f);

        // spawn second pin component (horizontal)
        GameObject horizontalStraight = Instantiate(PinStraightPiece);
        horizontalStraight.transform.position = center2;
        horizontalStraight.transform.rotation = rotation;
        horizontalStraight.transform.localScale = new Vector3(0.01f, Mathf.Sqrt(Mathf.Pow(target.x - corner.x, 2) + Mathf.Pow(target.z - corner.z, 2)) / 2, 0.01f);

        // spawn sphereical pin component to smoothe corner
        GameObject cornerPiece = Instantiate(PinCornerPiece);
        cornerPiece.transform.position = corner;
    }

}
