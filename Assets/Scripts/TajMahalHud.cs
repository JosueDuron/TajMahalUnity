using System;
using System.Collections;
using UnityEngine;

public sealed class TajMahalHud : MonoBehaviour
{
    public TajMahalLighting lighting;
    public TajMahalRain rain;
    public TajMahalCameraController cameraController;
    public bool showHelp=false, showHud=true, paused;
    float fps;
    GUIStyle label, title, panel, button;
    Texture2D panelTexture;
    Texture2D buttonNormalTexture, buttonHoverTexture, buttonPressedTexture;
    void ExitExperience()
    {
        paused=false;
        Time.timeScale=1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    IEnumerator Capture()
    {
        showHud=false; yield return new WaitForEndOfFrame();
        string path=System.IO.Path.Combine(Application.persistentDataPath,"TajMahal_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png");
        ScreenCapture.CaptureScreenshot(path); showHud=true;
    }
    void Update()
    {
        fps=Mathf.Lerp(fps,1f/Mathf.Max(Time.unscaledDeltaTime,.0001f),Time.unscaledDeltaTime*3f);
        if(Input.GetKeyDown(KeyCode.H)) showHelp=!showHelp;
        if(Input.GetKeyDown(KeyCode.F5)) showHud=!showHud;
        if(Input.GetKeyDown(KeyCode.F12)) StartCoroutine(Capture());
        if(Input.GetKeyDown(KeyCode.Escape)) paused=!paused;
        if(paused) Time.timeScale=0; else Time.timeScale=1;
    }
    void OnGUI()
    {
        float scale=Mathf.Clamp(Mathf.Min(Screen.width/1600f,Screen.height/600f),.72f,1.35f);
        if(label==null)
        {
            panelTexture=MakeGlassTexture(32,32,new Color(.25f,.31f,.38f,.70f),new Color(.10f,.14f,.19f,.74f),new Color(.94f,.98f,1f,.48f),new Color(.04f,.065f,.09f,.82f),8,2);
            buttonNormalTexture=MakeGlassTexture(64,32,new Color(.46f,.52f,.59f,.96f),new Color(.21f,.25f,.30f,.96f),new Color(.86f,.91f,.96f,.85f),new Color(.08f,.11f,.15f,.98f),8,3);
            buttonHoverTexture=MakeGlassTexture(64,32,new Color(.57f,.64f,.71f,.98f),new Color(.29f,.34f,.40f,.98f),new Color(.95f,.98f,1f,.92f),new Color(.10f,.14f,.18f,.98f),8,3);
            buttonPressedTexture=MakeGlassTexture(64,32,new Color(.18f,.22f,.27f,.98f),new Color(.37f,.42f,.48f,.98f),new Color(.06f,.09f,.12f,.98f),new Color(.79f,.84f,.89f,.82f),8,3);
            label=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(20*scale),wordWrap=true,normal={textColor=Color.white}};
            title=new GUIStyle(label){fontSize=Mathf.RoundToInt(28*scale),fontStyle=FontStyle.Bold};
            panel=new GUIStyle(GUI.skin.box){normal={background=panelTexture},border=new RectOffset(12,12,12,12),padding=new RectOffset(18,18,12,12)};
            button=new GUIStyle(GUI.skin.button){fontSize=Mathf.RoundToInt(19*scale),fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=false,border=new RectOffset(12,12,10,10)};
            button.normal.background=buttonNormalTexture;
            button.hover.background=buttonHoverTexture;
            button.active.background=buttonPressedTexture;
            button.focused.background=buttonNormalTexture;
            button.onNormal.background=buttonNormalTexture;
            button.onHover.background=buttonHoverTexture;
            button.onActive.background=buttonPressedTexture;
            button.onFocused.background=buttonNormalTexture;
        }
        label.fontSize=Mathf.RoundToInt(18*scale); title.fontSize=Mathf.RoundToInt(25*scale); button.fontSize=Mathf.RoundToInt(18*scale);
        panel.padding=new RectOffset(Mathf.RoundToInt(16*scale),Mathf.RoundToInt(16*scale),Mathf.RoundToInt(10*scale),Mathf.RoundToInt(10*scale));
        button.padding=new RectOffset(Mathf.RoundToInt(8*scale),Mathf.RoundToInt(8*scale),Mathf.RoundToInt(5*scale),Mathf.RoundToInt(5*scale));
        if(!showHud)return;
        float margin=14*scale, x=margin, width=Mathf.Min(360*scale,Screen.width-2*margin);
        float headerHeight=54*scale, helpButtonWidth=40*scale, pauseWidth=48*scale, left=x+16*scale;
        GUI.Box(new Rect(x,margin,width,headerHeight),GUIContent.none,panel);
        float helpX=x+width-helpButtonWidth-12*scale;
        GUI.Label(new Rect(left,margin+9*scale,width-helpButtonWidth-pauseWidth-54*scale,34*scale),"TAJ MAHAL",title);
        if(GUI.Button(new Rect(helpX,margin+7*scale,helpButtonWidth,40*scale),new GUIContent("?",showHelp?"Cerrar ayuda":"Abrir ayuda"),button)) showHelp=!showHelp;
        if(GUI.Button(new Rect(helpX-pauseWidth-8*scale,margin+7*scale,pauseWidth,40*scale),new GUIContent(paused?"▶":"Ⅱ",paused?"Reanudar":"Pausar"),button)) paused=!paused;
        if(showHelp)
        {
            float helpY=margin+headerHeight+8*scale;
            float availableHeight=Mathf.Max(90*scale,Screen.height-helpY-margin);
            float helpHeight=Mathf.Min(390*scale,availableHeight);
            GUI.Box(new Rect(x,helpY,width,helpHeight),GUIContent.none,panel);
            GUI.Label(new Rect(left,helpY+8*scale,width-32*scale,32*scale),"ESTADO",title);
            GUI.Label(new Rect(left,helpY+42*scale,width-32*scale,48*scale),$"Luz: {lighting.CurrentLabel} · {fps:0} FPS\nCámara: {(cameraController.firstPerson?"A pie":"Órbita")} · Lluvia: {(rain && rain.isRaining?"Sí":"No")}",label);
            GUI.Label(new Rect(left,helpY+91*scale,width-32*scale,32*scale),"CONTROLES",title);
            GUI.Label(new Rect(left,helpY+126*scale,width-32*scale,Mathf.Max(28*scale,helpHeight-136*scale)),"LUZ  1–4 · LLUVIA  5\nMOVER  WASD\nMIRAR ARRIBA / ABAJO  ↑ / ↓\nGIRAR  ← / → · VUELTA DE 180°  R\nCÁMARA  C · Órbita: botón derecho + arrastrar, rueda para zoom\nA PIE  Botón derecho captura · Espacio salta · Shift corre\nPAUSA  Esc · AYUDA  H · OCULTAR INTERFAZ  F5 · CAPTURA  F12",label);
        }
        if(paused)
        {
            float boxW=420*scale, boxH=260*scale, bx=(Screen.width-boxW)*.5f, by=(Screen.height-boxH)*.5f;
            GUI.Box(new Rect(bx,by,boxW,boxH),GUIContent.none,panel);
            GUI.Label(new Rect(bx+28*scale,by+18*scale,boxW-56*scale,44*scale),"PAUSA",title);
            if(GUI.Button(new Rect(bx+40*scale,by+84*scale,boxW-80*scale,58*scale),"Continuar",button)) paused=false;
            if(GUI.Button(new Rect(bx+40*scale,by+154*scale,boxW-80*scale,58*scale),"Salir",button)) ExitExperience();
        }
    }

    static Texture2D MakeGlassTexture(int width,int height,Color top,Color bottom,Color highlight,Color edge,int radius,int bevel)
    {
        Texture2D texture=new Texture2D(width,height,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        for(int y=0;y<height;y++)
        for(int x=0;x<width;x++)
        {
            float dx=Mathf.Min(x,width-1-x),dy=Mathf.Min(y,height-1-y);
            bool corner=(dx<radius&&dy<radius&&Mathf.Pow(dx-radius,2)+Mathf.Pow(dy-radius,2)>radius*radius);
            if(corner){texture.SetPixel(x,y,Color.clear);continue;}
            Color color=Color.Lerp(bottom,top,y/(float)(height-1));
            if(y>=height-bevel) color=Color.Lerp(color,highlight,.72f);
            else if(y<bevel||x<bevel||x>=width-bevel) color=Color.Lerp(color,edge,.62f);
            else if(y==height-bevel-1) color=Color.Lerp(color,highlight,.32f);
            texture.SetPixel(x,y,color);
        }
        texture.Apply();
        return texture;
    }
}
