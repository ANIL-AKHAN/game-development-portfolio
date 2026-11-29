using System;
using UnityEngine;

namespace MetroDrift
{
    public sealed partial class MetroRun
    {
        public int ActiveBranchPath {get;private set;}
        public long ActiveBranchChunk {get;private set;}=-1;
        public int LastBranchPath {get;private set;}
        public long LastBranchChunk {get;private set;}=-1;
        public int SafeBranchesCompleted {get;private set;}
        public int TechnicalBranchesCompleted {get;private set;}

        bool CanMoveInBranch(int lane)
        {return ActiveBranchPath==0||Distance>=ActiveBranchChunk*MetroChunkCatalog.Length+MetroBranchCatalog.Join||(ActiveBranchPath==2?lane==1:lane<=0);}

        // Called before AdvanceMovement; target records input intent at the decision plane.
        void PrepareBranchStep(float nextDistance)
        {
            if(Mode==MetroMode.Legacy)return;
            long chunk=(long)Math.Floor(Math.Max(0,Distance)/MetroChunkCatalog.Length);
            float origin=chunk*MetroChunkCatalog.Length;
            if(ActiveBranchPath==0&&Distance<origin+MetroBranchCatalog.Join&&nextDistance>=origin+MetroBranchCatalog.Decision&&MetroBranchCatalog.HasBranch(this,chunk))
            {ActiveBranchChunk=chunk;ActiveBranchPath=Target==1?2:1;}
        }
        bool CheckBranchDivider(Vector3 before,Vector3 after)
        {
            if(Mode==MetroMode.Legacy)return true;
            foreach(var item in Items)
            {
                if(item.kind!=ItemKind.BranchDivider)continue;
                float start=item.z+MetroBranchCatalog.DividerStart(Route)-MetroBranchCatalog.Decision;
                if(Swept(before,after,new Vector3(MetroBranchCatalog.DividerX-MetroBranchCatalog.DividerHalfWidth-.15f,-.5f,start),
                    new Vector3(MetroBranchCatalog.DividerX+MetroBranchCatalog.DividerHalfWidth+.15f,MetroBranchCatalog.DividerHeight+.5f,item.z+item.length)))
                {item.hit=true;EndWithLoss("Yol ayrımındaki güvenlik çitine çarptın. Ayrımdan önce yolunu seç.");return false;}
            }
            return true;
        }
        void ConfirmBranchProgress()
        {
            if(ActiveBranchPath==0||Distance<ActiveBranchChunk*MetroChunkCatalog.Length+MetroBranchCatalog.Join)return;
            LastBranchPath=ActiveBranchPath;LastBranchChunk=ActiveBranchChunk;
            if(ActiveBranchPath==2)TechnicalBranchesCompleted++;else SafeBranchesCompleted++;
            ActiveBranchPath=0;ActiveBranchChunk=-1;
        }
    }
}
