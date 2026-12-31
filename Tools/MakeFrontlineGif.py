"""Build the ZERO FRONTLINE showcase GIF and documentation stills from captured preview frames."""
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parent.parent
src = root / 'Artifacts/FrontlinePreview'
frames_dir = src / 'frames'
stills_dir = src / 'stills'
out_dir = root / 'Docs/Images'
out_dir.mkdir(parents=True, exist_ok=True)
tag = 'v1100'

frame_files = sorted(frames_dir.glob('frame_*.png'))
if not frame_files:
    raise SystemExit('No preview frames found. Run the player with --frontline-preview first.')

# 1) Showcase GIF: 640x360, 10 fps, shared adaptive palette for a compact looping party-game reel.
W, H = 640, 360
gif_frames = []
for path in frame_files:
    im = Image.open(path).convert('RGB').resize((W, H), Image.Resampling.LANCZOS)
    gif_frames.append(im.convert('P', palette=Image.Palette.ADAPTIVE, colors=128))
gif_path = out_dir / f'frontline-{tag}.gif'
gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=100, loop=0, optimize=True, disposal=2)
print('gif', gif_path, gif_path.stat().st_size, 'frames', len(gif_frames))

# 2) Documentation stills copied from the real-time preview capture.
mapping = {
    'select_falcon.png': f'frontline-{tag}-select-falcon.png',
    'select_bulwark.png': f'frontline-{tag}-select-bulwark.png',
    'select_lumen.png': f'frontline-{tag}-select-lumen.png',
    'select_vesper.png': f'frontline-{tag}-select-vesper.png',
    'gameplay_split.png': f'frontline-{tag}-coop-split.png',
    'boss_fight.png': f'frontline-{tag}-boss.png',
    'draft.png': f'frontline-{tag}-draft.png',
}
for a, b in mapping.items():
    p = stills_dir / a
    if p.is_file():
        im = Image.open(p).convert('RGB')
        im.save(out_dir / b, optimize=True)
        print('still', out_dir / b, (out_dir / b).stat().st_size)

# 3) Supplementary UI stills from the engine smoke capture, if present.
smoke = root / 'Artifacts/Smoke/shots'
extra = {
    'results_overlay.png': f'frontline-{tag}-results.png',
    'pause_overlay.png': f'frontline-{tag}-pause.png',
    'select_party.png': f'frontline-{tag}-select-party.png',
}
for a, b in extra.items():
    p = smoke / a
    if p.is_file():
        im = Image.open(p).convert('RGB')
        im.save(out_dir / b, optimize=True)
        print('still', out_dir / b, (out_dir / b).stat().st_size)
