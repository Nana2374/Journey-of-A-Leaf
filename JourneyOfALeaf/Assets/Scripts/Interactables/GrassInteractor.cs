using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrassInteractor : MonoBehaviour
{
    [SerializeField] private Transform leaf;

    void LateUpdate()
    {
        Shader.SetGlobalVector("_PlayerPos", transform.position);

        // If there's no leaf, or it's hidden, move its effect far away
        Vector3 leafPos = (leaf != null && leaf.gameObject.activeInHierarchy)
            ? leaf.position
            : new Vector3(99999f, 0f, 99999f);

        Shader.SetGlobalVector("_LeafPos", leafPos);
    }
}