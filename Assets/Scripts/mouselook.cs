using System;
using System.Collections;
using System.Net;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Networking;

public class Mouselook : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float mouseSensitivity = 100f;
    public Transform playerBody;


    // Raycast
    public float interactRange = 1f;
    public Transform InteractorSource;

    // Interact

    public GameObject pressEText;
    public TextMeshProUGUI purchaseScreen;


    // Recording
    private AudioClip recordedClip;
    private bool isRecording = false;
    private string microphoneDevice;


    float xRotatation = 0f;
    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        if (Microphone.devices.Length > 0)
        {
            microphoneDevice = Microphone.devices[0];
            Debug.Log("Mic detected: " + microphoneDevice);
        }
        else
        {
            Debug.LogError("No microphone found!");
        }
    }

    // Update is called once per frame
    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        xRotatation -= mouseY;
        xRotatation = Mathf.Clamp(xRotatation, -90f, 90f);

        
        transform.localRotation = Quaternion.Euler(xRotatation, 0f, 0f);
        playerBody.Rotate(Vector3.up * mouseX);

        
        Ray r = new Ray(InteractorSource.position, InteractorSource.forward);
        if (Physics.Raycast(r, out RaycastHit hit, 3f))
        {
            //Debug.Log("Hit: " + hit.collider.tag);
            if (hit.collider.CompareTag("NPC")){
                pressEText.SetActive(true);

                if (Input.GetKeyDown(KeyCode.E) && !isRecording)
                {
                    Debug.Log("E pressed");
                    //Ray r = new Ray(InteractorSource.position, InteractorSource.forward);
                    Debug.Log(hit.collider.gameObject);

                    StartRecording();
                }
                if (Input.GetKeyUp(KeyCode.E) && isRecording)
                {
                    StopRecording();
                    StartCoroutine(SendAudioToAPI(recordedClip, hit.collider.name));
                }
            }
            
            
        }
        else
        {
            pressEText.SetActive(false);
        }
        
    }


    void StartRecording()
    {
        if (microphoneDevice == null) return;

        recordedClip = Microphone.Start(microphoneDevice, false, 10, 44100); 
        isRecording = true;
        Debug.Log("Recording started...");
    }

    void StopRecording()
    {
        if (!isRecording) return;

        Microphone.End(microphoneDevice);
        isRecording = false;
        Debug.Log("Recording stopped!");
    }

    void PlayRecording()
    {
        if (recordedClip != null)
        {
            AudioSource audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = recordedClip;
            audioSource.Play();
            Debug.Log("Playing");
        }
    }

    public static byte[] HexStringToBytes(string hex)
    {
        int length = hex.Length;
        byte[] bytes = new byte[length / 2];
        for (int i = 0; i < length; i += 2)
        {
            bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
        }
        return bytes;
    }

    [Serializable]
    public class ApiResponse
    {
        public string text;
        public string character_name;
        public string audio_base64;
        public Boolean purchase_successful;
        public string item_purchased;
        public string deal_price;
    }

    private IEnumerator PlayAudioFromBytes(byte[] audioBytes)
    {
        string tempPath = System.IO.Path.Combine(Application.persistentDataPath, "temp_audio.mp3");
        System.IO.File.WriteAllBytes(tempPath, audioBytes);

        string fileUri = "file://" + tempPath;

        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(fileUri, AudioType.MPEG))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                GetComponent<AudioSource>().PlayOneShot(clip);
            }
            else
            {
                Debug.LogError("Failed to load audio: " + www.error);
            }
        }

        // Clean up
        if (System.IO.File.Exists(tempPath))
        {
            System.IO.File.Delete(tempPath);
        }
    }

    private IEnumerator HideMessageAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        purchaseScreen.text = "";
        purchaseScreen.gameObject.SetActive(false);
    }

    IEnumerator SendAudioToAPI(AudioClip clip, string character_name)
    {

        pressEText.GetComponent<TextMeshProUGUI>().text = "Please wait ...";

        Debug.Log("Uploading audio...");

        byte[] wavData = WavUtility.FromAudioClip(clip); 

        WWWForm form = new WWWForm();
        form.AddBinaryData("file", wavData, "recording.wav", "audio/wav");
        form.AddField("character_name",character_name);

        using (UnityWebRequest www = UnityWebRequest.Post("http://127.0.0.1:8000/upload", form))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                //Debug.Log("Upload success! Response: " + www.downloadHandler.text);
                ApiResponse response = JsonUtility.FromJson<ApiResponse>(www.downloadHandler.text);
                Debug.Log("Upload success! Response: " + "Purchase Done?: " + response.purchase_successful + " "+ response.item_purchased +" "+ response.deal_price + " from " + response.character_name);
                if (response.purchase_successful == true) {
                    purchaseScreen.text = "Item purchased: "+ response.item_purchased + " for " + response.deal_price + " coins";
                    purchaseScreen.gameObject.SetActive(true);
                    StartCoroutine(HideMessageAfterDelay(3f));

                }
                byte[] audioBytes = Convert.FromBase64String(response.audio_base64);
                StartCoroutine(PlayAudioFromBytes(audioBytes));
            }
            else
            {
                Debug.LogError("Upload failed: " + www.error);
            }
        }

        pressEText.GetComponent<TextMeshProUGUI>().text = "Hold 'E' to talk";
    }
}


