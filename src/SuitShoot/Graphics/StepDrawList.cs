namespace SuitShoot.Graphics;

/// <summary>One recorded draw call on a <see cref="StepDrawList"/>.</summary>
public abstract record SceneRequest;

/// <summary>A recorded <see cref="ISpriteDraw.DrawImage(string, float, float, float, float)"/>.</summary>
public sealed record ImageRequest(string Tex, float X, float Y, float W, float H) : SceneRequest;

/// <summary>A recorded <see cref="ISpriteDraw.DrawImage(string, Rect, Rect)"/>.</summary>
public sealed record ImageRectRequest(string Tex, Rect Dest, Rect Src) : SceneRequest;

/// <summary>A recorded <see cref="ISpriteDraw.DrawFrame"/>.</summary>
public sealed record FrameRequest(string Strip, int Frame, float X, float Y) : SceneRequest;

/// <summary>A recorded <see cref="ISpriteDraw.FillRectangle"/>.</summary>
public sealed record FillRectangleRequest(Argb Colour, float X, float Y, float W, float H) : SceneRequest;

/// <summary>A recorded <see cref="ISpriteDraw.DrawLine"/>.</summary>
public sealed record LineRequest(Argb Colour, float X1, float Y1, float X2, float Y2) : SceneRequest;

/// <summary>A recorded <see cref="ISpriteDraw.FillGradientEllipse"/>.</summary>
public sealed record GradientEllipseRequest(Argb Centre, Argb Surround, Rect Rect) : SceneRequest;

/// <summary>A recorded <see cref="ISpriteDraw.FillGradientRectangle"/>.</summary>
public sealed record GradientRectangleRequest(Argb Top, Argb Bottom, Rect Rect) : SceneRequest;

/// <summary>A recorded <see cref="ISpriteDraw.DrawString"/>.</summary>
public sealed record StringRequest(GameFont Font, string Text, Argb Colour, float X, float Y) : SceneRequest;

/// <summary>
/// The draw requests of one fixed step. The 2009 code drew inside its loop pass (frmSuitShoot.cs:4958-6070); here
/// the step records into this list, the loop clears it at the start of each step, and every frame replays the list
/// of the last step that ran into the <see cref="SpriteBatch"/> (a frame with no step redraws the same list).
/// A pure recorder with <see cref="ISpriteDraw"/>'s parameter lists. The camera stays at the origin, so no camera
/// position is carried.
/// </summary>
public sealed class StepDrawList : ISpriteDraw
{
    private readonly List<SceneRequest> _requests = [];

    public IReadOnlyList<SceneRequest> Requests => _requests;

    public void Clear() => _requests.Clear();

    public void DrawImage(string tex, float x, float y, float w, float h) =>
        _requests.Add(new ImageRequest(tex, x, y, w, h));

    public void DrawImage(string tex, Rect dest, Rect src) => _requests.Add(new ImageRectRequest(tex, dest, src));

    public void DrawFrame(string strip, int frame, float x, float y) =>
        _requests.Add(new FrameRequest(strip, frame, x, y));

    public void FillRectangle(Argb colour, float x, float y, float w, float h) =>
        _requests.Add(new FillRectangleRequest(colour, x, y, w, h));

    public void DrawLine(Argb colour, float x1, float y1, float x2, float y2) =>
        _requests.Add(new LineRequest(colour, x1, y1, x2, y2));

    public void FillGradientEllipse(Argb centre, Argb surround, Rect rect) =>
        _requests.Add(new GradientEllipseRequest(centre, surround, rect));

    public void FillGradientRectangle(Argb top, Argb bottom, Rect rect) =>
        _requests.Add(new GradientRectangleRequest(top, bottom, rect));

    public void DrawString(GameFont font, string text, Argb colour, float x, float y) =>
        _requests.Add(new StringRequest(font, text, colour, x, y));

    /// <summary>Calls the matching <see cref="SpriteBatch"/> method for every request, in recording order.</summary>
    public void ReplayInto(SpriteBatch batch)
    {
        foreach (var request in _requests)
        {
            switch (request)
            {
                case ImageRequest r:
                    batch.DrawImage(r.Tex, r.X, r.Y, r.W, r.H);
                    break;
                case ImageRectRequest r:
                    batch.DrawImage(r.Tex, r.Dest, r.Src);
                    break;
                case FrameRequest r:
                    batch.DrawFrame(r.Strip, r.Frame, r.X, r.Y);
                    break;
                case FillRectangleRequest r:
                    batch.FillRectangle(r.Colour, r.X, r.Y, r.W, r.H);
                    break;
                case LineRequest r:
                    batch.DrawLine(r.Colour, r.X1, r.Y1, r.X2, r.Y2);
                    break;
                case GradientEllipseRequest r:
                    batch.FillGradientEllipse(r.Centre, r.Surround, r.Rect);
                    break;
                case GradientRectangleRequest r:
                    batch.FillGradientRectangle(r.Top, r.Bottom, r.Rect);
                    break;
                case StringRequest r:
                    batch.DrawString(r.Font, r.Text, r.Colour, r.X, r.Y);
                    break;
            }
        }
    }
}
