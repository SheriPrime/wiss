using System;
using System.Collections.Generic;
using MilkMoon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The art and pointer hit boxes share a 480 x 270 coordinate system, origin top left.
internal sealed class HearthView
{
    [Serializable] class Layout { public Part[] parts = null; }
    [Serializable] class Part
    {
        public string name = null;
        public int x = 0, y = 0, w = 0, h = 0;
        [NonSerialized] public Rect uv;
    }
    readonly Dictionary<string, Part> parts = new();
    readonly List<RawImage> images = new();
    readonly List<TextMeshProUGUI> labels = new();
    readonly Canvas canvas;
    readonly Transform pictures;
    readonly Texture2D texture;
    readonly TMP_FontAsset font;
    int imageIndex, labelIndex;
    public static readonly Color Cream = new Color32(255,239,200,255);
    public static readonly Color Ink = new Color32(54,29,42,255);
    public static readonly Color Gold = new Color32(255,199,93,255);

    public HearthView(GameObject root, HearthAssets assets)
    {
        texture = assets.sheet;
        font = MilkMoonAssets.Load().font;
        foreach (var p in JsonUtility.FromJson<Layout>(assets.layout.text).parts)
        {
            p.uv = new Rect((float)p.x/texture.width, 1f-(float)(p.y+p.h)/texture.height,
                (float)p.w/texture.width, (float)p.h/texture.height);
            parts.Add(p.name, p);
        }
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 210;
        root.AddComponent<PixelCanvas>().canvas = canvas;
        pictures = new GameObject("Kitchen", typeof(RectTransform)).transform;
        pictures.SetParent(root.transform, false);
    }

    public Vector2 ToBench(Vector2 pixel) => new(
        240 + (pixel.x-Screen.width*.5f)/canvas.scaleFactor,
        135 - (pixel.y-Screen.height*.5f)/canvas.scaleFactor);

    public void Begin()
    {
        imageIndex = labelIndex = 0;
        Box(240,135,Screen.width/canvas.scaleFactor+2,Screen.height/canvas.scaleFactor+2,Ink);
    }

    public void End()
    {
        for (int i=imageIndex; i<images.Count; i++) images[i].enabled = false;
        for (int i=labelIndex; i<labels.Count; i++) labels[i].enabled = false;
    }

    static void Place(RectTransform rect, float x, float y, float w, float h)
    {
        var size = new Vector2(Mathf.Round(w), Mathf.Round(h));
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(Mathf.Round(x-size.x/2)-240,135-Mathf.Round(y-size.y/2)) + new Vector2(size.x,-size.y)*.5f;
    }

    public void Box(float x,float y,float w,float h,Color color) => Draw("pixel",x,y,w,h,tint:color);

    public void Draw(string name, float x, float y, float w=0, float h=0, float angle=0, Color? tint=null)
    {
        var part = parts[name];
        if (imageIndex == images.Count)
        {
            var item = new GameObject("Layer",typeof(RectTransform)).AddComponent<RawImage>();
            item.transform.SetParent(pictures,false);
            item.raycastTarget = false;
            item.texture = texture;
            images.Add(item);
        }
        var image = images[imageIndex++];
        image.enabled = true;
        image.uvRect = part.uv;
        image.color = tint ?? Color.white;
        Place(image.rectTransform,x,y,w>0?w:part.w,h>0?h:part.h);
        image.rectTransform.localRotation = Quaternion.Euler(0,0,angle);
    }

    public void Text(string value,float x,float y,int size=11,Color? color=null)
    {
        if (labelIndex == labels.Count)
        {
            var item = new GameObject("Caption",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            item.transform.SetParent(canvas.transform,false);
            item.font = font;
            item.raycastTarget = false;
            item.alignment = TextAlignmentOptions.Center;
            item.textWrappingMode = TextWrappingModes.NoWrap;
            item.wordSpacing = 24;
            labels.Add(item);
        }
        var label = labels[labelIndex++];
        label.enabled = true;
        label.fontSize = size;
        label.color = color ?? Cream;
        label.text = value;
        Place(label.rectTransform,x,y,240,24);
    }
}
