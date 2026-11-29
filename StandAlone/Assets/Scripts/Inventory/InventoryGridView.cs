using UnityEngine;
using UnityEngine.UI;

namespace Nightfall
{
    public sealed class InventoryGridView
    {
        public const float Cell=54;
        public readonly RectTransform Root;
        public GridInventory Grid {get;private set;}
        readonly float cellSize;
        readonly RectTransform tiles;
        readonly RectTransform viewport;
        readonly Image ghost;
        readonly Text ghostLabel;
        public InventoryGridView(Transform parent,GridInventory grid,float left,float top,RectTransform viewport = null, float cellSize = Cell)
        {
            this.cellSize = cellSize;
            Grid=grid;
            this.viewport = viewport;
            Root=InventoryWindow.Rect(parent,"Grid",left,top,grid.Width*cellSize,grid.Height*cellSize);
            for(int y=0;y<grid.Height;y++)for(int x=0;x<grid.Width;x++)
                InventoryWindow.Panel(Root,"Cell",x*cellSize,y*cellSize,cellSize-2,cellSize-2,Ui.Surface);
            tiles=InventoryWindow.Rect(Root,"Items",0,0,grid.Width*cellSize,grid.Height*cellSize);
            ghost=InventoryWindow.Panel(Root,"Placement preview",0,0,cellSize,cellSize,Ui.Paper);
            ghostLabel=Ui.Label(ghost.transform,"",Vector2.zero,Vector2.one,17,Color.white,TextAnchor.MiddleCenter);
            ghost.gameObject.SetActive(false);
        }
        public void Render(GridItem selected)
        {
            for(int i=tiles.childCount-1;i>=0;i--){var child=tiles.GetChild(i).gameObject;child.SetActive(false);Object.Destroy(child);}
            foreach(var item in Grid.Items)
            {
                if(!item.Revealed)continue;
                Color quality=InventoryWindow.QualityColor(item.Data.Quality);
                quality.a = item == selected ? .52f : .30f;
                var tile = InventoryWindow.Panel(tiles, item.Data.Name, item.X*cellSize+1, item.Y*cellSize+1,
                    item.Width*cellSize-4, item.Height*cellSize-4, quality);
                var icon = Ui.Panel(tile.transform, Vector2.one*.5f, Vector2.one*.5f, Color.white);
                icon.raycastTarget = false;
                icon.sprite = Resources.Load<Sprite>(item.Data.IconPath);
                icon.preserveAspect = true;
                float padding = Mathf.Min(12f, cellSize * .25f);
                icon.rectTransform.sizeDelta = new Vector2(item.Data.Width*cellSize-padding, item.Data.Height*cellSize-padding);
                if (item.Rotated) icon.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                if (item.Data.AmmoTier > 0)
                    Ui.Label(tile.transform,item.AmmoCount.ToString(),Vector2.zero,new Vector2(.94f,.48f),15,Ui.Paper,TextAnchor.LowerRight);
                if (!icon.sprite)
                {
                    icon.enabled = false;
                    Ui.Label(tile.transform, item.Data.ShortName, Vector2.zero, Vector2.one, 15, Ui.Paper, TextAnchor.MiddleCenter);
                }
            }
            ghost.transform.SetAsLastSibling();
        }
        public bool CellAt(Vector2 screen,out int x,out int y)
        {
            if (viewport && !RectTransformUtility.RectangleContainsScreenPoint(viewport,screen))
            {
                x = y = 0;
                return false;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root,screen,null,out var point);
            x=Mathf.FloorToInt(point.x/cellSize);y=Mathf.FloorToInt(-point.y/cellSize);
            return x>=0&&y>=0&&x<Grid.Width&&y<Grid.Height;
        }
        public void Preview(GridItem item,int x,int y,bool rotated,bool valid)
        {
            if(item==null){ghost.gameObject.SetActive(false);return;}
            ghost.gameObject.SetActive(true);
            int w=item.Data.WidthAt(rotated),h=item.Data.HeightAt(rotated);
            var rect=ghost.rectTransform;rect.anchoredPosition=new Vector2(x*cellSize,-y*cellSize);rect.sizeDelta=new Vector2(w*cellSize-2,h*cellSize-2);
            ghost.color=valid?new Color(1,1,1,.85f):new Color(0,0,0,.82f);
            ghostLabel.color=valid?Color.black:Color.white;
            ghostLabel.text=valid?"放置":"无效";
        }
    }
}
