open System
open SkiaSharp
open RhythmBase.RhythmDoctor.Components
open RhythmBase.Global.Components
open RhythmBase.RhythmDoctor.Events
open System.Collections.Generic
open RhythmBase.RhythmDoctor.Utils
open QuadTree

let frameCount = 600 //6963
let GetFrame(frameNumber: int): SKBitmap =
    @$"E:\30698\Videos\新建文件夹\Timeline 1_{frameNumber:D8}.png" |> SKBitmap.Decode
let ToSKRectI(rect: QuadRect) =
    SKRectI(rect.X, rect.Y, rect.X + rect.Width, rect.Y + rect.Height)

let ToRDRectN(rect: SKRectI, width: int, height: int) =
    RDRectN(
        float32 ((float rect.Left) / (float width)) * 100f,
        float32 (1. - (float rect.Top) / (float height)) * 100f,
        float32 ((float rect.Right) / (float width)) * 100f,
        float32 (1. - (float rect.Bottom) / (float height)) * 100f
    )
let level: RDLevel = new RDLevel()
let pool: DecorationPool = new DecorationPool(level, "")
let mutable rectsAdded: (SKRectI * int) list = []
let beatOf(frame: int): RDBeat =
    let t = float frame / 30.0
    t |> float |> TimeSpan.FromSeconds |> level.Calculator.BeatOf
for i in 0 .. frameCount do
    let frame = GetFrame i
    let width = frame.Width
    let height = frame.Height
    let width43 = int ((float frame.Height * 1.13))
    let area = SKRectI.Create((width - width43) / 2, 0, width43, height)
    let qt = GetQuadTree frame area 6
    let rects = QuadTreeToRects qt ((width - width43) / 2) 0 width43 height |> List.map ToSKRectI
    let rectsToAdd = rects |> List.except (rectsAdded |> List.map fst)
    let rectsToRemove: (SKRectI * int) list = rectsAdded |> List.filter (fun r -> not (List.contains (fst r) rects))
    for r in rectsToRemove do
        let deco = pool.Applicate(beatOf(snd r), beatOf i)
        let move = new Move()
        let rdrect = ToRDRectN(fst r, width, height)
        move.Beat <- beatOf(snd r)
        move.Position <- rdrect.Location
        move.Scale <- RDSizeN(rdrect.Width * 3.52f / 32f, rdrect.Height * 1.98f / 31f)
        move.Pivot <- RDPointN(0f, 0f)
        deco.Add move
    rectsAdded <- rectsAdded |> List.except rectsToRemove
    rectsAdded <- rectsAdded @ (rectsToAdd |> List.map (fun r -> (r, i)))
    printfn "Frame %d: +%d -%d" i rectsToAdd.Length rectsToRemove.Length
pool.Flush()
for deco in level.Decorations do
    deco.Visible <- false
printfn "Events: %d, Decorations: %d" level.Count level.Decorations.Count
level.SaveToFile @"E:\30698\Videos\badapple.rdlevel"