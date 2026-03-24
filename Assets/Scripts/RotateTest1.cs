using UnityEngine;
public class RotateTest1 : MonoBehaviour {
    [SerializeField] private float rotationSpeed = 10.0f;
    void Update() {
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
    }
}