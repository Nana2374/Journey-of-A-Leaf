using UnityEngine;

public class GrassInteractor : MonoBehaviour
{
    [SerializeField] private Transform leaf;

    [Header("Leaf height above the player's pivot")]
    [SerializeField] private float fullEffectHeight = 0.3f;
    [SerializeField] private float noEffectHeight = 0.6f;
    [SerializeField] private float currentHeight; // just for reading in the Inspector

    void LateUpdate()
    {
        Shader.SetGlobalVector("_PlayerPos", transform.position);

        float amount = 0f;

        if (leaf != null && leaf.gameObject.activeInHierarchy)
        {
            currentHeight = leaf.position.y - transform.position.y;
            amount = Mathf.InverseLerp(noEffectHeight, fullEffectHeight, currentHeight);
            Shader.SetGlobalVector("_LeafPos", leaf.position);
        }

        Shader.SetGlobalFloat("_LeafAmount", amount);
    }
}