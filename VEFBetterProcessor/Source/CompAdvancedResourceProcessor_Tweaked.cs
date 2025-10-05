using System.Collections.Generic;
using System.Linq;
using PipeSystem;
using RimWorld;
using UnityEngine;
using Verse;

namespace VEFBetterProcessor;

public class CompAdvancedResourceProcessor_Tweaked : CompAdvancedResourceProcessor
{
    public QualityCategory selectedQuality = QualityCategory.Normal;
    
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        
        ProcessDef firstProcesses = Props.processes
            .Where(process => process.researchPrerequisites == null || (process.researchPrerequisites != null && Enumerable.Any(process.researchPrerequisites, p => !p.IsFinished)))
            .OrderBy(x => x.priorityInBillList).FirstOrDefault();

        if (firstProcesses != null)
        {
            ProcessStack.AddProcess(firstProcesses,parent,-1);
        }
        
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        ProcessDef currentTargetProcess = ProcessStack.Processes.FirstOrDefault()?.Def;
        ThingDef currentTargetThing = currentTargetProcess?.results.FirstOrDefault()?.thing;
        Command_Action command_Action = new Command_Action
        {
            icon = currentTargetThing?.GetUIIconForStuff(currentTargetThing) ?? ContentFinder<Texture2D>.Get("UI/Designators/Cancel"),
            defaultIconColor = currentTargetThing?.uiIconColor ?? Color.white,
            defaultLabel = currentTargetProcess?.results.FirstOrDefault()?.thing.LabelCap ?? "VEFBetterProcessor.None".Translate(),
            defaultDesc = currentTargetProcess?.description ?? "VEFBetterProcessor.NoneDescription".Translate(),
            action = () =>
            {
                Find.WindowStack.Add(new FloatMenu(GizmoProcessesOptions()));
            }
        };
        
        yield return command_Action;
        
        foreach (Gizmo gizmo in base.CompGetGizmosExtra())
        {
            yield return gizmo;
        }
        
    }
    
    /// <summary>
    /// All processes as list of FloatMenuOption for the Gizmo
    /// </summary>
    public List<FloatMenuOption> GizmoProcessesOptions()
    {
        List<FloatMenuOption> processesOptions = new List<FloatMenuOption>();
        List<ProcessDef> processes = Props.processes.OrderBy(x => x.priorityInBillList).ToList();
        for (int i = 0; i < processes.Count; i++)
        {
            var process = processes[i];
            if (process.researchPrerequisites != null && process.researchPrerequisites.Any(p => !p.IsFinished)) continue;
            var label = "";
            if (process.labelOverride != "")
            {
                label = process.labelOverride;
            }
            else
            {
                var name = process.results[0].thing != null
                ? process.results[0].thing.LabelCap.ToStringSafe()
                : process.results[0].pipeNet.resource.name;

                label = "PipeSystem_MakeProcess".Translate(name);
                if (process.results[0].count > 1)
                {
                    label += " x" + process.results[0].count;
                }
            }


            processesOptions.Add(new FloatMenuOption(label, () =>
                {
                    foreach (Process stackProcess in ProcessStack.Processes.ToList())
                    {
                        ProcessStack.Delete(stackProcess);
                    }
                    ProcessStack.AddProcess(process, parent, -1, selectedQuality);
                },
                 process.results[0].thing, null, false, MenuOptionPriority.Default,
                 (Rect rect) => process.DoProcessInfoWindow(i, rect),
                 null, 29f,
                 (Rect rect) => process.results[0].thing != null && Widgets.InfoCardButton(rect.x + 5f, rect.y + (rect.height - 24f) / 2f, process.results[0].thing),
                 null, true));
        }

        if (processesOptions.Count == 0)
        {
            processesOptions.Add(new FloatMenuOption("PipeSystem_NoProcessAvailable".Translate(), () => {}));
        }
        
        processesOptions.Add(new FloatMenuOption(
            "VEFBetterProcessor.None".Translate(),
            () =>
                {
                    foreach (Process stackProcess in ProcessStack.Processes.ToList())
                    {
                        ProcessStack.Delete(stackProcess);
                    }
                },
            ContentFinder<Texture2D>.Get("UI/Designators/Cancel"),
            Color.white
            ));

        return processesOptions;
        
    }
}