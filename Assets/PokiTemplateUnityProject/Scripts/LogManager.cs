using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class LogManager : MonoBehaviour
{
    public static LogManager instance;
    public TextMeshProUGUI logText; // Reference to the TextMeshProUGUI component
    [SerializeField] private int maxLogMessages = 10; // Maximum number of log messages
    private Queue<string> logMessages = new Queue<string>(); // Queue to store log messages

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }else if (instance != null)
        {
            Destroy(gameObject);
        }
    }

    // Method to add a message to the log
    public void AddLogMessage(string message)
    {
        // Mirror the message in the browser console / editor console as well
        Debug.Log(message);

        // If there are more messages than the limit, remove the oldest one
        while (logMessages.Count >= Mathf.Max(1, maxLogMessages))
        {
            logMessages.Dequeue();
        }

        // Add the new message to the queue
        logMessages.Enqueue(message);

        // Update the log text
        UpdateLogText();
    }

    // Updates the TextMeshProUGUI component with the current messages
    private void UpdateLogText()
    {
        if (logText == null)
        {
            return;
        }

        logText.text = string.Join("\n", logMessages.ToArray());
    }
}
