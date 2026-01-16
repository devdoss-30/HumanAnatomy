using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class swipe_menu : MonoBehaviour
{
    public Scrollbar scrollbar;
    float scroll_pos = 0;
    float[] pos;

    void Start()
    {
        // Initialize positions based on number of children
        int childCount = transform.childCount;
        pos = new float[childCount];
        float distance = 1f / (childCount - 1f);

        for (int i = 0; i < childCount; i++)
        {
            pos[i] = distance * i;
        }
    }

    void Update()
    {
        if (Input.GetMouseButton(0))
        {
            scroll_pos = scrollbar.value;
        }
        else
        {
            // Snap to nearest item
            for (int i = 0; i < pos.Length; i++)
            {
                if (scroll_pos < pos[i] + (0.5f * (1f / (pos.Length - 1))) &&
                    scroll_pos > pos[i] - (0.5f * (1f / (pos.Length - 1))))
                {
                    scrollbar.value = Mathf.Lerp(scrollbar.value, pos[i], 0.1f);
                }
            }
        }

        // Scale items based on selection
        for (int i = 0; i < pos.Length; i++)
        {
            float distance = Mathf.Abs(scroll_pos - pos[i]);
            if (distance < (0.5f / (pos.Length - 1)))
            {
                transform.GetChild(i).localScale = Vector2.Lerp(
                    transform.GetChild(i).localScale, new Vector2(1f, 1f), 0.1f);
            }
            else
            {
                transform.GetChild(i).localScale = Vector2.Lerp(
                    transform.GetChild(i).localScale, new Vector2(0.8f, 0.8f), 0.1f);
            }
        }
    }
}
