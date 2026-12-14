using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bullet : MonoBehaviour
{
    [Header("Variables")]
    public float Speed           = 40;
    public float MoveStrength    = 30;
    public int Damage            = 10;
    public int DestroyDelay      = 10;

    public float PitchRange = 10;

    [Space(15)]
    [Header("Particles")]
    public ParticleSystem BloodParticles;
    public ParticleSystem GroundHitParticles;


    [HideInInspector] public string SpawnSource;
    private Rigidbody2D rb;
    private Vector2 Velocity;

    private LevelController levelController;

    public float SpawnMoveMult = 0.1f;




    private void Awake()
    {
        rb = gameObject.GetComponent<Rigidbody2D>();
        Velocity = transform.right * Speed;
        rb.linearVelocity = Velocity;

        //ignores collision with other bullets
        Physics2D.IgnoreLayerCollision(gameObject.layer, gameObject.layer, true);

        if (SceneManager.GetActiveScene().buildIndex != 0)
        {
            levelController = GameObject.FindGameObjectWithTag("World").GetComponent<LevelController>();
        }

        StartCoroutine(DestroyAfterDelay());
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        GameObject Hit = collision.gameObject;
        switch (Hit.tag)
        {
            case "Player":
                Hit.GetComponent<Player>().BulletHit();
                break;
            case "Agent Limb":
                Hit.GetComponentInParent<Agent>().BulletHit(Damage);
                MoveObject(Hit);
                ParticleSystem ParticleAgent = Instantiate(BloodParticles, transform.position, transform.rotation);
                PlayAudioRandomPitch(ParticleAgent.GetComponent<AudioSource>(), PitchRange);
                break;
            case "Button":
                Hit.GetComponent<Button>().Activate();
                break;
            case "Barrel":
                ExplosiveBarrel BarrelScript = Hit.GetComponent<ExplosiveBarrel>();
                if (!BarrelScript.Exploded)
                {
                    BarrelScript.Explode();
                }
                break;
            case "Ground":
                float zRotation = Mathf.Atan2(collision.contacts[0].normal.y, collision.contacts[0].normal.x) * Mathf.Rad2Deg;
                ParticleSystem ParticleGround = Instantiate(GroundHitParticles, transform.position, Quaternion.Euler(0, 0, zRotation - 90));
                var main = ParticleGround.main;
                main.startColor = levelController.TileMapColor;
                PlayAudioRandomPitch(ParticleGround.GetComponent<AudioSource>(), PitchRange);
                break;
            case "Bouncy":
                Vector2 a = collision.GetContact(0).normal; //normal vector of surface of collider
                Vector2 b = new Vector2(Mathf.Cos(gameObject.transform.rotation.eulerAngles.z * Mathf.Deg2Rad),
                                        Mathf.Sin(gameObject.transform.rotation.eulerAngles.z * Mathf.Deg2Rad)) * -1; //vector of where the bullet is coming from
                float angle = (Mathf.Atan2(a.y, a.x) - Mathf.Atan2(b.y, b.x)) * Mathf.Rad2Deg;

                Instantiate(gameObject, gameObject.transform.position + new Vector3(a.x, a.y, 0) * SpawnMoveMult, 
                            Quaternion.Euler(0, 0, gameObject.transform.rotation.eulerAngles.z + 2 * angle + 180));
                
                break;
                
        }
        Rigidbody2D Hitrb = Hit.GetComponent<Rigidbody2D>();
        if (Hitrb != null)
        {
            MoveObject(Hit);
        }
        Destroy(gameObject);
    }
    private void MoveObject(GameObject obj)
    {
        Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
        rb.AddForceAtPosition(Velocity * MoveStrength / 100, transform.position, ForceMode2D.Force);
    }
    IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(DestroyDelay);
        Destroy(gameObject);
    }
    private void PlayAudioRandomPitch(AudioSource audio, float range)
    {
        range /= 100;
        audio.pitch = Random.Range(1 - range, 1 + range);
        audio.Play();
    }
}
