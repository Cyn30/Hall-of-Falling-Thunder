using System.Collections;
using Gamekit3D;
using UnityEngine;

public sealed class GuardStoneLift : MonoBehaviour
{
    [SerializeField] private GrenadierBehaviour guard;
    [SerializeField] private Transform[] stones;
    [SerializeField] private AudioSource doorSound;
    [SerializeField] private float liftHeight = 7.5f;
    [SerializeField, Min(0.01f)] private float liftDuration = 3f;
    private Damageable guardHealth;
    private bool opened;

    private void Start()
    {
        if (!guard) return;
        guardHealth = guard.GetComponentInChildren<Damageable>(true);
        if (guardHealth) guardHealth.OnDeath.AddListener(Open);
    }

    private void OnDestroy()
    {
        if (guardHealth) guardHealth.OnDeath.RemoveListener(Open);
    }

    public void Open()
    {
        if (opened) return;
        opened = true;
        StartCoroutine(Lift());
    }

    private IEnumerator Lift()
    {
        var starts = new Vector3[stones.Length];
        Vector3 center = Vector3.zero;
        int count = 0;
        for (int i = 0; i < stones.Length; i++)
        {
            if (!stones[i]) continue;
            starts[i] = stones[i].localPosition;
            center += stones[i].position;
            count++;
        }
        if (count > 0 && doorSound && doorSound.clip)
        {
            var soundObject = new GameObject("石门开启音效");
            soundObject.transform.position = center / count;
            var source = soundObject.AddComponent<AudioSource>();
            source.clip = doorSound.clip;
            source.outputAudioMixerGroup = doorSound.outputAudioMixerGroup;
            source.volume = doorSound.volume;
            source.pitch = doorSound.pitch;
            source.spatialBlend = doorSound.spatialBlend;
            source.spatialize = doorSound.spatialize;
            source.minDistance = doorSound.minDistance;
            source.maxDistance = doorSound.maxDistance;
            source.rolloffMode = doorSound.rolloffMode;
            source.Play();
            Destroy(soundObject, source.clip.length + 1f);
        }
        for (float elapsed = 0; elapsed < liftDuration; elapsed += Time.deltaTime)
        {
            MoveStones(starts, Mathf.SmoothStep(0f, liftHeight, elapsed / liftDuration));
            yield return null;
        }
        MoveStones(starts, liftHeight);
    }

    private void MoveStones(Vector3[] starts, float height)
    {
        for (int i = 0; i < stones.Length; i++)
            if (stones[i]) stones[i].localPosition = starts[i] + Vector3.up * height;
    }
}
