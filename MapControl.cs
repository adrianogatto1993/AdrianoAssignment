using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace UwvMapApp
{
    // map renderer
    public class MapControl : Control
    {
        public List<GeoPoint> BackgroundPoints = new List<GeoPoint>();
        public List<OverlayPoint> OverlayPoints = new List<OverlayPoint>();

        public bool HasOrigin = false;
        public GeoPoint Origin;

        public MapControl()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.Clear(BackColor);

            RectangleF viewport = CalculateMapViewport();

            DrawBackground(g, viewport);
            DrawOverlay(g, viewport);
            DrawOrigin(g, viewport);
        }

        private void DrawBackground(Graphics g, RectangleF viewport)
        {
            using (SolidBrush brush = new SolidBrush(Color.Black))
            {
                for (int i = 0; i < BackgroundPoints.Count; i++)
                {
                    PointF px = Geo.ProjectToPixel(BackgroundPoints[i], viewport);
                    g.FillRectangle(brush, px.X, px.Y, 1, 1);
                }
            }
        }

        private void DrawOverlay(Graphics g, RectangleF viewport)
        {
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(160, Color.Red)))
            using (Pen outline = new Pen(Color.DarkRed, 1))
            {
                for (int i = 0; i < OverlayPoints.Count; i++)
                {
                    OverlayPoint p = OverlayPoints[i];
                    PointF px = Geo.ProjectToPixel(p.Location, viewport);

                    float radius = 3f + Math.Min(20f, p.Count / 20f);

                    g.FillEllipse(fill, px.X - radius, px.Y - radius, radius * 2, radius * 2);
                    g.DrawEllipse(outline, px.X - radius, px.Y - radius, radius * 2, radius * 2);
                }
            }
        }

        private void DrawOrigin(Graphics g, RectangleF viewport)
        {
            if (!HasOrigin) return;

            PointF px = Geo.ProjectToPixel(Origin, viewport);

            using (Pen pen = new Pen(Color.Blue, 2))
            {
                g.DrawLine(pen, px.X - 6, px.Y, px.X + 6, px.Y);
                g.DrawLine(pen, px.X, px.Y - 6, px.X, px.Y + 6);
            }
        }

        // Fits the map
        private RectangleF CalculateMapViewport()
        {
            float w = ClientSize.Width;
            float h = ClientSize.Height * 1.8f;

            if (w <= 0 || h <= 0)
                return new RectangleF(0, 0, 0, 0);

            float mapAspect = Geo.MapAspectRatio;
            float controlAspect = w / h;

            if (controlAspect > mapAspect)
            {
                float viewportHeight = h;
                float viewportWidth = viewportHeight * mapAspect;
                float left = (w - viewportWidth) / 2f;
                return new RectangleF(left, 0, viewportWidth, viewportHeight);
            }

            float viewportWidth2 = w;
            float viewportHeight2 = viewportWidth2 / mapAspect;
            float top = (h - viewportHeight2) / 2f;

            return new RectangleF(0, top, viewportWidth2, viewportHeight2);
        }
    }
}
