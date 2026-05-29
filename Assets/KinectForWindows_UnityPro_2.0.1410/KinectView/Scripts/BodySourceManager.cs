#if KINECT_UNITY_PLUGIN
using UnityEngine;
using Windows.Kinect;

public class BodySourceManager : MonoBehaviour
{
    private KinectSensor _Sensor;
    private BodyFrameReader _Reader;
    private Body[] _Data;
    private bool _loggedStartState;
    private bool _loggedFirstFrame;
    private bool _loggedFirstTrackedBody;

    public Body[] GetData()
    {
        return _Data;
    }

    void Start()
    {
        _Sensor = KinectSensor.GetDefault();

        if (_Sensor != null)
        {
            _Reader = _Sensor.BodyFrameSource.OpenReader();

            if (!_Sensor.IsOpen)
            {
                _Sensor.Open();
            }
        }

        if (!_loggedStartState)
        {
            Debug.Log($"[BodySourceManager] Start sensorPresent={_Sensor != null} readerPresent={_Reader != null} sensorOpen={(_Sensor != null && _Sensor.IsOpen)}");
            _loggedStartState = true;
        }
    }

    void Update()
    {
        if (_Reader == null)
        {
            return;
        }

        var frame = _Reader.AcquireLatestFrame();
        if (frame == null)
        {
            return;
        }

        if (!_loggedFirstFrame)
        {
            Debug.Log("[BodySourceManager] First body frame acquired.");
            _loggedFirstFrame = true;
        }

        if (_Data == null)
        {
            _Data = new Body[_Sensor.BodyFrameSource.BodyCount];
        }

        frame.GetAndRefreshBodyData(_Data);

        if (!_loggedFirstTrackedBody)
        {
            for (int i = 0; i < _Data.Length; i++)
            {
                var body = _Data[i];
                if (body != null && body.IsTracked)
                {
                    Debug.Log($"[BodySourceManager] First tracked body detected at index {i}.");
                    _loggedFirstTrackedBody = true;
                    break;
                }
            }
        }

        frame.Dispose();
    }

    void OnApplicationQuit()
    {
        if (_Reader != null)
        {
            _Reader.Dispose();
            _Reader = null;
        }

        if (_Sensor != null)
        {
            if (_Sensor.IsOpen)
            {
                _Sensor.Close();
            }

            _Sensor = null;
        }
    }
}
#else
using UnityEngine;

public class BodySourceManager : MonoBehaviour
{
}
#endif
