using UnityEngine;

public class AsteroidOrbit : MonoBehaviour
{
    private Transform center;

    [Header("Настройки орбиты")]
    public bool clockwise = true; // Галочка: по часовой стрелке
    public Vector3 orbitAxis = new Vector3(0, 1, 0); // Ось вращения (Y = 1 дает движение по X и Z)
    
    private float orbitSpeed;
    private Vector3 spinAxis;
    private float spinSpeed;

    void Start()
    {
        center = transform.parent;

        // Задаем случайную скорость полета
        orbitSpeed = Random.Range(10f, 40f); 
        
        // Если стоит галочка "по часовой", разворачиваем направление
        if (clockwise)
        {
            orbitSpeed = -orbitSpeed;
        }
        
        // Скорость и ось кувыркания самого камня
        spinSpeed = Random.Range(20f, 80f);
        spinAxis = Random.insideUnitSphere.normalized;
    }

    void Update()
    {
        if (center != null)
        {
            // Летим по орбите вокруг центра по заданной оси
            transform.RotateAround(center.position, orbitAxis, orbitSpeed * Time.deltaTime);
        }
        
        // Независимо кувыркаемся
        transform.Rotate(spinAxis * spinSpeed * Time.deltaTime);
    }
}