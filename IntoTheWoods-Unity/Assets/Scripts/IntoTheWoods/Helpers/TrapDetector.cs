using System;
using IntoTheWoods.Characters;
using UnityEngine;

public class TrapDetector : MonoBehaviour {
    private bool wasTriggered;

    [SerializeField] private Transform spawnPosition;
    [SerializeField] private Falcon falcon;
    [SerializeField] private GameObject subFalcon;
    [SerializeField] private GameObject falconParticleSystem;

    private void OnEnable() {
        falconParticleSystem.GetComponent<ParticleSystemEndedNotifier>().ParticleSystemDone += OnParticleSystemDone;
    }

    private void OnDisable() {
        if (falconParticleSystem != null) {
            falconParticleSystem.GetComponent<ParticleSystemEndedNotifier>().ParticleSystemDone -= OnParticleSystemDone;
        }
    }

    private void OnParticleSystemDone() {
        subFalcon.SetActive(true);
    }

    private void OnTriggerEnter2D(Collider2D other) {
        if (wasTriggered || !(other.CompareTag("Haensel") || other.CompareTag("Gretel"))) {
            return;
        }

        wasTriggered = true;
        if (falcon.ResetToIdle()) {
            subFalcon.SetActive(false);
            falcon.transform.position = spawnPosition.position;
            falcon.transform.localScale = spawnPosition.localScale;
            falconParticleSystem.SetActive(true);
        }
    }
}
