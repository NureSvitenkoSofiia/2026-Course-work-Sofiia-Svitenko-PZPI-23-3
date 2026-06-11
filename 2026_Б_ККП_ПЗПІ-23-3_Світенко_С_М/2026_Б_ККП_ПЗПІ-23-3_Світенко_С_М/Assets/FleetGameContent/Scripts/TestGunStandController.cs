using System.Collections;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    public class TestGunStandController : MonoBehaviour
    {
        [SerializeField] private Transform aimTransform;
        [SerializeField] private GunController gunController;
        [SerializeField] private float strikePeriodSeconds;
        [SerializeField] private AudioSource strikeAudio;

        private void Start()
        {
            StartCoroutine(StrikePeriodically());
        }

        private IEnumerator StrikePeriodically()
        {
            for (;;)
            {
                yield return new WaitForSeconds(strikePeriodSeconds);
                
                gunController.InitiateFire();
                strikeAudio.Play();
            }
        }

        private void Update()
        {
            gunController.SetGunDirectionByTargetTransform(aimTransform);
        }
    }
}
