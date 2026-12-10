using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class CurvedText : MonoBehaviour
{
    [SerializeField] float radius = 900f;

    TMP_Text text;

    void Awake() => text = GetComponent<TMP_Text>();

    void OnEnable()
    {
        text.OnPreRenderText += Bend;
        text.ForceMeshUpdate();
    }

    void OnDisable() => text.OnPreRenderText -= Bend;

    void Bend(TMP_TextInfo info)
    {
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible) continue;
            Vector3[] v = info.meshInfo[c.materialReferenceIndex].vertices;
            int k = c.vertexIndex;
            var mid = new Vector3((v[k].x + v[k + 2].x) * 0.5f, c.baseLine, 0f);
            float a = mid.x / radius;
            var onArc = new Vector3(Mathf.Sin(a) * radius, c.baseLine - (1f - Mathf.Cos(a)) * radius, 0f);
            Quaternion turn = Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg);
            for (int j = 0; j < 4; j++) v[k + j] = onArc + turn * (v[k + j] - mid);
        }
    }
}
