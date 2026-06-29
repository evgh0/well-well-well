using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor.MemoryProfiler;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class JumperWire : ComponentObject
{

    [SerializeField] private Material[] colors;
    [SerializeField] private GameObject wireStraightPiece;
    [SerializeField] private GameObject wireCornerPiece;
    [SerializeField] private GameObject terminalTemplate;
    [SerializeField] private float wireHeight;

    public void PlaceBetween(Terminal from, Terminal to, List<Vector3> corners, int colorIdx)
    {
        Vector3 first = from.transform.position + (corners[0] - from.transform.position).normalized * this.transform.localScale.x / 10;
        Vector3 last = to.transform.position + (corners[corners.Count - 1] - to.transform.position).normalized * this.transform.localScale.x / 10;

        Vector3 center = (to.transform.position + from.transform.position) / 2;
        center.y = componentHeight;
        this.transform.position = center;


        corners.Insert(0, first);
        corners.Append(last);

        GameObject start = Instantiate(terminalTemplate, first, Quaternion.identity, this.transform);
        GameObject end = Instantiate(terminalTemplate, last, Quaternion.identity, this.transform);

        this.terminals[0] = start.GetComponent<Terminal>();
        this.terminals[1] = end.GetComponent<Terminal>();

        terminals[0].SetConnection(from);
        terminals[1].SetConnection(to);
        from.SetConnection(terminals[0]);
        to.SetConnection(terminals[1]);

        terminals[0].ConstructPin();
        terminals[1].ConstructPin();

        for (int i = 0; i < corners.Count-1; i++)
        {
            Vector3 posCurrent = new Vector3(corners[i].x, corners[i].y + wireHeight, corners[i].z);
            Vector3 posNext = new Vector3(corners[i+1].x, corners[i+1].y + wireHeight, corners[i+1].z);

            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, posNext - posCurrent);

            if(i > 0)
            {
                GameObject corner = Instantiate(wireCornerPiece, posCurrent, Quaternion.identity, this.transform);
                corner.GetComponent<MeshRenderer>().material = colors[colorIdx];
            }

            GameObject straight = Instantiate(wireStraightPiece, (posCurrent + posNext) / 2, rotation, this.transform);
            straight.transform.localScale = new Vector3(0.03f, (posNext-posCurrent).magnitude / 2, 0.03f);
            straight.GetComponent<MeshRenderer>().material = colors[colorIdx];

        }
    }
}
