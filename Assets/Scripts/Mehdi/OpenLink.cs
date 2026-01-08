using UnityEngine;

public class OpenLink : MonoBehaviour
{
    public void OpenDocs()
    {
        Application.OpenURL("https://docs.google.com/document/d/1HHGFqKCoDH-OakGerkkkZ79T_YNihTCyoJ7Yb_zHNBU/edit?usp=sharing");
    }
}