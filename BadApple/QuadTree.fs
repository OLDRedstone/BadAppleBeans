module QuadTree
open SkiaSharp

type QuadTreeNode =
    | Leaf of IsBlack: bool
    | Node of
        leftTop: QuadTreeNode *
        rightTop: QuadTreeNode *
        leftBottom: QuadTreeNode *
        rightBottom: QuadTreeNode

type QuadRect = { X: int; Y: int; Width: int; Height: int }

let private isRegionUniform (bmp: SKBitmap) (rect: SKRectI) =
    if rect.Width = 0 || rect.Height = 0 then true, false
    else
        let mutable allBlack = true
        let mutable allWhite = true
        for i in rect.Left .. rect.Right - 1 do
            for j in rect.Top .. rect.Bottom - 1 do
                let color = bmp.GetPixel(i, j)
                let isBlack = color.Red <= byte 127 
                allBlack <- allBlack && isBlack
                allWhite <- allWhite && not isBlack
        if allBlack then true, true
        elif allWhite then true, false
        else false, false

let rec BuildQuadTree (bmp: SKBitmap) (rect: SKRectI) (maxDepth: int) : QuadTreeNode =
    let uniform, isBlack = isRegionUniform bmp rect
    if uniform || maxDepth = 0 || rect.Width = 1 || rect.Height = 1 then
        Leaf(isBlack)
    else
        let x = rect.Left
        let y = rect.Top
        let hw = rect.Width / 2
        let hh = rect.Height / 2
        let w1 = rect.Width - hw
        let h1 = rect.Height - hh
        Node(
            BuildQuadTree bmp (SKRectI.Create(x, y, hw, hh)) (maxDepth - 1), // leftTop
            BuildQuadTree bmp (SKRectI.Create((x + hw), y, w1, hh)) (maxDepth - 1), // rightTop
            BuildQuadTree bmp (SKRectI.Create(x, (y + hh), hw, h1)) (maxDepth - 1), // leftBottom
            BuildQuadTree bmp (SKRectI.Create((x + hw), (y + hh), w1, h1)) (maxDepth - 1) // rightBottom
        )

let GetQuadTree (bmp: SKBitmap) (limit: SKRectI) (maxDepth: int) : QuadTreeNode =
    BuildQuadTree bmp limit maxDepth

let rec QuadTreeToRects (node: QuadTreeNode) (x: int) (y: int) (w: int) (h: int) : QuadRect list =
    match node with
    | Leaf leaf when leaf -> [{ X = x; Y = y; Width = w; Height = h }]
    | Leaf _ -> []
    | Node (lt, rt, lb, rb) ->
        let hw = w / 2
        let hh = h / 2
        let w1 = w - hw
        let h1 = h - hh
        (QuadTreeToRects lt x y hw hh) @
        (QuadTreeToRects rt (x + hw) y w1 hh) @
        (QuadTreeToRects lb x (y + hh) hw h1) @
        (QuadTreeToRects rb (x + hw) (y + hh) w1 h1)
