using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(Animator))]

[RequireComponent(typeof(CharacterController))]
public class PlayerHealthSystem : MonoBehaviour, IDamageable
{

    [Header("Health Setting")]

    public float deathTime = 2f;

    public float fullHealth = 1500f;

    private float Health;

    public float CurrentHealth => Health;

    private Animator animator;

    private CharacterController controller;

    private Rigidbody[] ragdollRigBody;

    private Collider[] ragdollCollider;

    private PlayerCombat combat;

    private PlayerMovement movement; 

    [Header("External setting")]

    public Image HealthSystemMeter;

    public Camera playerCamera;

    public GameObject bloodEffect;

    public DeathScreen deathUI;

    public bool isDead = false; 

    public event Action Dead;

    void Start()
    {
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();

        ragdollRigBody = GetComponentsInChildren<Rigidbody>();
        ragdollCollider = GetComponentsInChildren<Collider>();
    
        combat = GetComponent<PlayerCombat>();
        movement = GetComponent<PlayerMovement>();

        SetRagdollState(false);

        Health = fullHealth;
        RefreshHealthMeter();
    }

    public void SetCurrentHealth(float value)
    {
        if (isDead || float.IsNaN(value) || float.IsInfinity(value)) return;
        Health = Mathf.Clamp(value, 0f, fullHealth);
        RefreshHealthMeter();
        CheckDeath();
    }

    public void SetMaxHealth(float value)
    {
        if (isDead || float.IsNaN(value) || float.IsInfinity(value)) return;
        fullHealth = Mathf.Max(1f, value);
        Health = Mathf.Clamp(Health, 0f, fullHealth);
        RefreshHealthMeter();
    }

    private void RefreshHealthMeter()
    {
        if (HealthSystemMeter != null)
            HealthSystemMeter.fillAmount = fullHealth > 0f ? Health / fullHealth : 0f;
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (isDead) return;
        
        Health -= amount;

        RefreshHealthMeter();

        if (bloodEffect != null)
        {
            GameObject blood = Instantiate(bloodEffect, hitPoint, Quaternion.LookRotation(hitNormal));

            Destroy(blood, 1.5f);
        }

        CheckDeath();
    }

    private void CheckDeath()
    {
        if (!isDead && Health <= 0)
        {
            isDead = true;

            Dead?.Invoke();

            PlayerDead(); 
        }
        
    }

    IEnumerator SetDeathUI()
    {
        yield return new WaitForSecondsRealtime(deathTime);

        if (deathUI != null)
        {
            deathUI.SlideIn();
        }

        Time.timeScale = 0f;
    }

    public void PlayerDead()
    {
        EnableRagdoll();

        StartCoroutine(SetDeathUI());
    }

    private void SetRagdollState(bool isRagdollActive)
    {
        foreach (Rigidbody rb in ragdollRigBody)
        {
            rb.isKinematic = !isRagdollActive; 
        }

        foreach (Collider col in ragdollCollider)
        {
            if (col.gameObject == this.gameObject)
            {
                continue;
            }
            
            if (col != controller) 
            {
                col.isTrigger = !isRagdollActive;
            }
        }
    }

    public void EnableRagdoll()
    {   
        controller.enabled = false;

        movement.enabled = false;

        combat.enabled = false;

        animator.enabled = false;

        // Camera camera = Camera.main;

        // playerCamera.transform.SetParent(null);

        SetRagdollState(true);
    }


}
