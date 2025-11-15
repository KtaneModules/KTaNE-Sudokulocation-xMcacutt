using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spin : MonoBehaviour
{
	public float factorMin = 10f;
	public float factorMax = 100f;
	public Vector3 rotationAxis = Vector3.up;
	public float inertia = 2f;
	public float changeInterval = 2f;

	private float currentSpeed = 0f;
	private float targetSpeed = 0f;
	private float timeSinceChange = 0f;

	void Update()
	{
		timeSinceChange += Time.deltaTime;

		if (timeSinceChange >= changeInterval)
		{
			targetSpeed = Random.Range(factorMin, factorMax) * (Random.value > 0.5f ? 1 : -1);
			timeSinceChange = 0f;
		}
		currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * inertia);
		transform.Rotate(rotationAxis, currentSpeed * Time.deltaTime);
	}
}
