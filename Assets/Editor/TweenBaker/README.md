# Tween Baker

Tween Baker is an editor-only tool that samples DOTween Free easing functions into ordinary animation clip keyframes. Open **Window > Animation > Tween Baker**. DOTween Free must be installed while using the tool; the baked clips do not need it to play.

## Apply easing

1. Open Unity's Animation window and select the GameObject and animation clip. Tween Baker follows the active clip, or you can drag a standalone `.anim` file into the Clip field.
2. Expand each property in Tween Baker, then tick two or more keys. With three keys selected, each adjacent selected pair is baked. Selection in Unity's Animation window is not automatically transferred.
3. Choose an ease and a quality level. The graph shows the mathematical easing and sample points; Back and Elastic can extend past the graph's 0 and 1 lines. Increase quality for closer approximation.
   For Bounce presets, **Bounce Intensity** scales the rebounds: 0 removes them, 1 is DOTween's original shape, and 2 doubles their size. The start and end values stay fixed.
4. Choose how to treat unselected keys inside each interval. The default protects them and stops the bake; **Ease Each Segment** keeps them and eases between them; **Replace** asks before deleting them.
5. Click **Apply Easing**. The clip changes in the Animation window. Press Ctrl+Z to undo the entire operation, or Ctrl+Y to redo; save the project to persist it.

Stop Animation window recording and exit Play Mode before applying. Imported model clips and other read-only clips are intentionally excluded. Object-reference, discrete, and quaternion rotation curves are excluded. Euler rotation curves can be used. Curve samples use straight-line tangents, so they approximate, rather than exactly reproduce, the mathematical easing between samples. Bounce impact times are inserted in addition to regular samples. Preview dots show regular samples; extra bounce impact points are not currently shown.

## PANIC title example

1. Select the PANIC title, open its existing animation, and add matching scale X and Y keys at the start and 0.44 seconds later: **1.7** then **1.0**. Don't change the position keys.
2. Open Tween Baker and confirm the correct clip appears. Expand the X and Y scale properties and tick both keys for each.
3. Select **OutBounce**, choose **High (32)** for a closer approximation, then click **Apply Easing**.
4. Scrub in Unity's Animation window. The title should bounce as it settles at scale 1. Undo if you want the original keys back.

## Verification and limitations

Open **Window > General > Test Runner**, select **EditMode**, and run the `TweenBaker.Editor.Tests` tests. You can also run **Window > Animation > Run Tween Baker Core Checks** in Edit Mode to exercise the sampler and intermediate-key policies. Read the Console for maximum between-key errors. The menu checks do not test asset persistence, Undo, multiple-curve batching, or the Animation window UI; verify those manually on a disposable clip before using production animations. This tool does not yet read Unity's selected keyframes through reflection, provide adaptive sampling or Flash presets, or offer an interactive motion preview. It does not modify the original DOTween or URflow files.

Once you've verified this tool against your animations and confirmed no other part of the project relies on URflow, remove URflow using its package manager entry or its installed Assets folder as appropriate. Check Unity's Console and existing animations afterwards. Keep a Git checkpoint before removing it.
