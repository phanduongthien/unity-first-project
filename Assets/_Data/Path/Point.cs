using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Unity.VisualScripting;
using UnityEngine;

public class Point : SaiMonoBehaviour
{
    [SerializeField] protected Point nextPoint;
 
    public Point NextPoint => nextPoint;
    protected void Reset()
    {
        this.LoadNextPoint();
    }
    public virtual void LoadNextPoint()
    {
        int siblingIndex = transform.GetSiblingIndex();
        if (transform.parent == null)
        {
           // Debug.LogWarning(transform.name + ": Không có parent", gameObject);
            return;
        }
        if (siblingIndex + 1 >= transform.parent.childCount)
        {
          //  Debug.Log(transform.name + ": Đây là Point cuối", gameObject);
            return;
        }
        Transform nextSibling = transform.parent.GetChild(siblingIndex + 1);
        this.nextPoint = nextSibling.GetComponent<Point>();
        if (this.nextPoint == null)
        {
            //Debug.LogWarning(
            //    transform.name + ": Point tiếp theo " +
            //    nextSibling.name + " chưa có Point.cs!",
            //    nextSibling.gameObject
            //);
            return;
        }
        Debug.Log(
            transform.name + " -> " + this.nextPoint.name,
            gameObject
        );
    }
}
