using System.Collections.Generic;
using System.Linq;
using PipeSystem;
using RimWorld;
using UnityEngine;
using Verse;

namespace VEFBetterProcessor;

public class CompAdvancedResourceProcessor_Tweaked : CompAdvancedResourceProcessor
{
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        
        ProcessDef firstProcesses = Props.processes
            .Where(process => process.researchPrerequisites == null || Enumerable.Any(process.researchPrerequisites, p => p.IsFinished))
            .OrderBy(x => x.priorityInBillList).FirstOrDefault();

        if (firstProcesses != null)
        {
            ProcessStack.AddProcess(firstProcesses,parent,-1);
        }
        
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        Process currentTargetProcess = ProcessStack.Processes.FirstOrDefault();
        ProcessDef currentTargetProcessDef = currentTargetProcess?.Def;
        ThingDef currentTargetThing = currentTargetProcessDef?.results.FirstOrDefault()?.thing;
        string defaultLabel = currentTargetThing?.LabelCap ?? currentTargetProcessDef?.labelOverride ?? "VEFBetterProcessor.None".Translate();
        string iconPath = currentTargetProcessDef?.uiIconPath ?? "UI/Designators/Cancel";
        yield return new Command_Action
        {
            icon = currentTargetThing?.GetUIIconForStuff(currentTargetThing) ?? ContentFinder<Texture2D>.Get(iconPath),
            defaultIconColor = currentTargetThing?.uiIconColor ?? Color.white,
            defaultLabel = defaultLabel,
            defaultDesc = currentTargetProcessDef?.description ?? "VEFBetterProcessor.NoneDescription".Translate(),
            action = () =>
            {
                Find.WindowStack.Add(new FloatMenu(GizmoProcessesOptions()));
            }
        };

        if (currentTargetProcess != null && currentTargetThing != null && currentTargetThing.FollowQualityThingFilter())
        {
            yield return new Command_Action
            {
                icon = ContentFinder<Texture2D>.Get($"UI/QualitySelectors/IP_Quality{currentTargetProcess.qualityToOutput.ToString()}"),
                defaultIconColor = currentTargetThing?.uiIconColor ?? Color.white,
                defaultLabel = currentTargetProcess.qualityToOutput.ToString(),
                defaultDesc = currentTargetProcess.ticksOrQualityTicks.ToStringTicksToDays(),
                action = () =>
                {
                    Find.WindowStack.Add(new FloatMenu(currentTargetProcess.QualitySelections));
                }
            };
        }
        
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
                    ProcessStack.AddProcess(process, parent, -1);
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