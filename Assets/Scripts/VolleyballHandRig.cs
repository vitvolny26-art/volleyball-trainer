using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class VolleyballHandRig : MonoBehaviour
{
    [SerializeField] Transform eyeCamera;
    [SerializeField] Vector3 rightReadyWrist = new Vector3(.20f, -.285f, .42f);
    [SerializeField] Vector3 leftReadyWrist = new Vector3(-.20f, -.285f, .42f);
    SkinnedMeshRenderer skin;
    readonly Dictionary<string, Transform> map = new Dictionary<string, Transform>();
    readonly Dictionary<Transform, (Vector3 position, Quaternion rotation)> rest = new Dictionary<Transform, (Vector3, Quaternion)>();
    public int BoneCount => map.Count;

    void Awake()
    {
        if (!eyeCamera) eyeCamera = transform.parent;
        Bind();
        SetReadyPose();
    }
    public void Bind()
    {
        if (!eyeCamera) eyeCamera = transform.parent;
        skin = GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (!skin) throw new InvalidOperationException("HANDS001 skinned mesh missing");
        map.Clear(); rest.Clear();
        foreach (var b in skin.bones)
        {
            if (!b) continue;
            map[b.name] = b;
            rest[b] = (b.localPosition, b.localRotation);
        }
    }
    public void SetReadyPose()
    {
        if (map.Count == 0) Bind();
        Pose(rightReadyWrist, leftReadyWrist, new Vector3(-.11f, .28f, .95f), new Vector3(.11f, .28f, .95f));
    }
    // Wrist targets and direction vectors are in eye-camera coordinates.
    // These are visual skeletal targets only; not ball physics or tracking.
    public void Pose(Vector3 rightWrist, Vector3 leftWrist, Vector3 rightDirection, Vector3 leftDirection)
    {
        if (map.Count == 0) Bind();
        foreach (var p in rest)
        {
            p.Key.localPosition = p.Value.position;
            p.Key.localRotation = p.Value.rotation;
        }
        Solve("R", 1f, rightWrist, rightDirection);
        Solve("L", -1f, leftWrist, leftDirection);
    }
    void Solve(string suffix, float side, Vector3 wrist, Vector3 digitDirection)
    {
        Transform upper = map["upper_arm." + suffix];
        Transform forearm = map["forearm." + suffix];
        Transform handControl = map["hand." + suffix + ".control"];
        Transform hand = map["hand." + suffix];
        Transform middle = map["f_middle.03." + suffix];
        Transform index = map["palm_index." + suffix];
        Transform pinky = map["palm_pinky." + suffix];

        // The FBX hand control is independent from the forearm hierarchy.
        // Move it to the solved anatomical wrist, not just rotate the arm.
        Vector3 shoulder = upper.position;
        float l1 = Vector3.Distance(shoulder, forearm.position);
        float l2 = Vector3.Distance(forearm.position, handControl.position);
        Vector3 axisLocal = forearm.InverseTransformDirection(handControl.position - forearm.position).normalized;
        Vector3 desired = eyeCamera.TransformPoint(wrist);
        Vector3 delta = desired - shoulder;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(l1-l2)+.005f, l1+l2-.004f);
        Vector3 axis = delta.normalized;
        if(axis.sqrMagnitude < .001f) axis = eyeCamera.forward;
        Vector3 target = shoulder + axis * distance;
        Vector3 bend = Vector3.ProjectOnPlane(eyeCamera.TransformDirection(new Vector3(side*.43f,-1f,.04f)), axis).normalized;
        if(bend.sqrMagnitude < .001f) bend = eyeCamera.right*side;
        float along = (l1*l1 - l2*l2 + distance*distance)/(2f*distance);
        float elbowHeight = Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));
        Vector3 elbow = shoulder+axis*along+bend*elbowHeight;
        upper.rotation = Quaternion.FromToRotation(forearm.position-shoulder, elbow-shoulder)*upper.rotation;
        forearm.rotation = Quaternion.FromToRotation(forearm.TransformDirection(axisLocal), target-forearm.position)*forearm.rotation;
        handControl.position = target;

        Vector3 currentDigit = (middle.position-hand.position).normalized;
        Vector3 currentThumb = (index.position-pinky.position).normalized;
        Vector3 requestedDigit = eyeCamera.TransformDirection(digitDirection).normalized;
        Vector3 requestedThumb = eyeCamera.TransformDirection(new Vector3(-side*.91f,.38f,.04f)).normalized;
        handControl.rotation = Quaternion.LookRotation(requestedDigit,requestedThumb)
             * Quaternion.Inverse(Quaternion.LookRotation(currentDigit,currentThumb))
             * handControl.rotation;
    }
}

