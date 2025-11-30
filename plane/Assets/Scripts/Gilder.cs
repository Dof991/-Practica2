using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Gilder : MonoBehaviour
{
    #region Settings & Components
    [SerializeField] private Transform _wingCP;

    [Header("Плотность воздуха")]
    [SerializeField] private float _airDensity = 1.225f;

    [Header("Аэродиномические характеристики крыла")]
    [SerializeField] private float _wingArea = 1.5f;
    [SerializeField] private float _wingAspect = 8.0f;
    [SerializeField] private float _wingCDD = 0.02f;
    [SerializeField] private float _wingClaplha = 5.5f;

    private Rigidbody _rigidbody;
    private JetEngine _jetEngine;
    #endregion

    #region Physics State
    private Vector3 _vPoint;
    private Vector3 _worldVelocity;
    private float _speadMS;
    private float _alphaRad;

    
    private float _cl, _cd, _qDyn, _lMag, _dMag, _qlidek;


    private bool IsGround;
    private float _startPosition;
    #endregion

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (_jetEngine == null)
        {
            _jetEngine = GetComponent<JetEngine>();
        }
    }

    private void FixedUpdate()
    {
      
        if (transform.position.y - 0.5f > _startPosition && IsGround)
        {
            // _wingCP.localEulerAngles = new Vector3(0, 180, 0);
        }

      
        _vPoint = _rigidbody.GetPointVelocity(_wingCP.position);
        _speadMS = _vPoint.magnitude;

        Vector3 flowDir = (-_vPoint).normalized;
        Vector3 xChord = _wingCP.forward;
        Vector3 zUP = _wingCP.up;
        Vector3 ySpan = _wingCP.right;

        // Angle calculation
        float flowX = Vector3.Dot(lhs: flowDir, rhs: xChord);
        float flowZ = Vector3.Dot(lhs: flowDir, rhs: zUP);
        _alphaRad = Mathf.Atan2(y: flowZ, flowX);

        // Coefficients
        _cl = _wingClaplha * _alphaRad;
        _cd = _wingCDD + _cl * _cl / (Mathf.PI * _wingAspect * 0.85f);

        // Forces
        _qDyn = 0.5f * _airDensity * _speadMS * _speadMS;
        _lMag = _qDyn * _wingArea * _cl;
        _dMag = _qDyn * _wingArea * _cd;

        // Applying Physics
        Vector3 Ddir = -flowDir;
        Vector3 liftDir = Vector3.Cross(lhs: flowDir, rhs: ySpan);
        liftDir.Normalize();

        Vector3 L = _lMag * liftDir;
        Vector3 D = _dMag * Ddir;

        _rigidbody.AddForceAtPosition(L + D, _wingCP.position, ForceMode.Force);
    }

    private void StepOne()
    {
        Vector3 xChord = _wingCP.forward;
        Vector3 zUP = _wingCP.up;

        Vector3 flowDir = _speadMS > 0 ? _worldVelocity.normalized : _wingCP.forward;

        float flowX = Vector3.Dot(lhs: flowDir, rhs: xChord);
        float flowZ = Vector3.Dot(lhs: flowDir, rhs: zUP);

        _alphaRad = Mathf.Atan2(y: flowZ, flowX);
    }

    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Ground"))
        {
            _startPosition = transform.position.y;
            IsGround = true;
        }
    }

    private void OnGUI()
    {
        // Настройки стилей
        GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.8f, 0.8f, 0.8f) } 
        };

        GUIStyle valueStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight,
            
            normal = { textColor = new Color(0.2f, 0.9f, 1f) }
        };

        GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
        
        boxStyle.normal.background = MakeTex(2, 2, new Color(0.1f, 0.1f, 0.15f, 0.9f));

        // Размеры
        float moduleWidth = 240;
        float rightMargin = 20;
        float startY = 20;
        float gap = 10; // Расстояние между табличками

        
        float height1 = 110;
        Rect r1 = new Rect(Screen.width - moduleWidth - rightMargin, startY, moduleWidth, height1);

        GUILayout.BeginArea(r1, boxStyle);
        GUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 10, 10) });
        DrawHeader("FLIGHT DATA");
        DrawRow("True Airspeed", $"{_speadMS:F1} m/s", labelStyle, valueStyle);
        DrawRow("Speed (KMH)", $"{(int)(_speadMS * 3.6f)} km/h", labelStyle, valueStyle);
        DrawRow("Altitude", $"{transform.position.y:F0} m", labelStyle, valueStyle);
        DrawRow("Vertical Spd", $"{_rigidbody.linearVelocity.y:F1} m/s", labelStyle, valueStyle);
        GUILayout.EndVertical();
        GUILayout.EndArea();

        
        float height2 = 145;
        Rect r2 = new Rect(Screen.width - moduleWidth - rightMargin, startY + height1 + gap, moduleWidth, height2);

        GUILayout.BeginArea(r2, boxStyle);
        GUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 10, 10) });
        DrawHeader("AERODYNAMICS");
        DrawRow("Angle of Attack", $"{_alphaRad * Mathf.Rad2Deg:F1}°", labelStyle, valueStyle);
        DrawRow("Lift Coeff (Cl)", $"{_cl:F2}", labelStyle, valueStyle);
        DrawRow("Drag Coeff (Cd)", $"{_cd:F3}", labelStyle, valueStyle);

        
        float uiGlide = _cd != 0 ? _cl / _cd : 0;
        DrawRow("L/D Ratio", $"{uiGlide:F1}", labelStyle, valueStyle);

        GUILayout.Space(5);
        DrawRow("Lift Force", $"{(int)_lMag} N", labelStyle, valueStyle);
        DrawRow("Drag Force", $"{(int)_dMag} N", labelStyle, valueStyle);
        GUILayout.EndVertical();
        GUILayout.EndArea();

        
        if (_jetEngine != null)
        {
            float height3 = 90;
            Rect r3 = new Rect(Screen.width - moduleWidth - rightMargin, startY + height1 + height2 + gap * 2, moduleWidth, height3);

            GUILayout.BeginArea(r3, boxStyle);
            GUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 10, 10) });
            DrawHeader("ENGINE SYSTEM");
            DrawRow("Throttle", $"{_jetEngine._throttle01:P0}", labelStyle, valueStyle);

            
            GUILayout.BeginHorizontal();
            GUILayout.Label("Afterburner", labelStyle);

            
            Color oldC = GUI.color;
            GUI.color = _jetEngine._afterBurner ? new Color(1f, 0.3f, 0.3f) : Color.gray;
            GUILayout.Label(_jetEngine._afterBurner ? "ON" : "OFF", new GUIStyle(valueStyle) { alignment = TextAnchor.MiddleRight });
            GUI.color = oldC;

            GUILayout.EndHorizontal();

            DrawRow("Thrust Output", $"{(int)_jetEngine._lastAppliedThrust} N", labelStyle, valueStyle);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }

    
    private void DrawHeader(string title)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = 12,
            margin = new RectOffset(0, 0, 0, 5),
            normal = { textColor = Color.white }
        };
        GUILayout.Label($"[ {title} ]", style);
    }

   
    private void DrawRow(string label, string val, GUIStyle sL, GUIStyle sV)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, sL);
        GUILayout.Label(val, sV);
        GUILayout.EndHorizontal();
    }

    private Texture2D MakeTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; ++i) pix[i] = col;
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }
}