using System.Collections;
using UnityEngine;
using TMPro;

public class AdvancedTypewriter : MonoBehaviour
{
    [Header("References")]
    public TMP_Text textDisplay;
    public AudioSource audioSource;
    public AudioClip[] typingClips; // Assign your 3 clips here

    [Header("Settings")]
    public float typeSpeed = 0.05f;
    [Range(0.01f, 0.2f)] public float pitchRange = 0.1f;
    public bool stopSoundOnSpaces = true;

    private string fullText;

    void Start()
    {
        fullText = textDisplay.text;
        textDisplay.text = "";
        StartCoroutine(TypeText());
    }

    IEnumerator TypeText()
    {
        foreach (char letter in fullText.ToCharArray())
        {
            textDisplay.text += letter;

            // 1. Skip sound for spaces if desired
            if (stopSoundOnSpaces && char.IsWhiteSpace(letter))
            {
                yield return new WaitForSeconds(typeSpeed);
                continue;
            }

            // 2. Randomize which of the 3 clips plays
            AudioClip randomClip = typingClips[Random.Range(0, typingClips.Length)];

            // 3. Add slight pitch variation so it never sounds identical
            audioSource.pitch = Random.Range(1f - pitchRange, 1f + pitchRange);
            audioSource.PlayOneShot(randomClip);

            // 4. Punctuation Pause (adds realism)
            if (letter == '.' || letter == '?' || letter == '!')
                yield return new WaitForSeconds(typeSpeed * 5);
            else if (letter == ',')
                yield return new WaitForSeconds(typeSpeed * 3);
            else
                yield return new WaitForSeconds(typeSpeed);
        }
    }
}