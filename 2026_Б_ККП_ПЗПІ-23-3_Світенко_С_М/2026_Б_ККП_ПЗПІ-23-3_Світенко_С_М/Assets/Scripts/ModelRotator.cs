using UnityEngine;

public class ModelRotator : MonoBehaviour
{
    [Header("Rotation Settings")]
    [Tooltip("Set 1 or -1 for the axis you want to rotate around (e.g., X=0, Y=1, Z=0).")]
    public Vector3 rotationAxis = Vector3.up; 
    
    [Tooltip("Rotation speed in degrees per second.")]
    public float speed = 20f;

    [Tooltip("Space.Self for local rotation, Space.World for global rotation.")]
    public Space rotationSpace = Space.Self;

    void Update() 
    {
        transform.Rotate(rotationAxis.normalized * speed * Time.deltaTime, rotationSpace);
    }
}