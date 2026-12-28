"""Encode the real native-player Frostfall Rift showcase and copy proof stills."""
import hashlib
import json
from pathlib import Path
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parent.parent
source = root / 'Artifacts/RiftPreview'
captured = json.loads((source / 'timing.json').read_text(encoding='utf8'))['seconds']
indices = list(range(0, len(captured), 2))
if indices[-1] != len(captured) - 1:
    indices.append(len(captured) - 1)
times = [captured[i] for i in indices]
frames = []
for i in indices:
    with Image.open(source / f'frame{i:04d}.png') as frame:
        frames.append(frame.resize((800, 450), Image.Resampling.LANCZOS)
                      .convert('P', palette=Image.Palette.ADAPTIVE, colors=128))
ticks = [round((t - times[0]) * 100) for t in times]
durations = [max(20, (ticks[i + 1] - ticks[i]) * 10) for i in range(len(ticks) - 1)]
durations.append(durations[-1])
output = root / 'Docs/Images/rift-party-v0140.gif'
frames[0].save(output, save_all=True, append_images=frames[1:], duration=durations,
               loop=0, disposal=2, optimize=True)
for source_name, target_name in [('40-rift-lobby', 'rift-lobby-v0140'), ('41-rift-draft', 'rift-draft-v0140'),
                                 ('42-rift-coop-split', 'rift-coop-v0140'), ('43-rift-revive', 'rift-revive-v0140'),
                                 ('46-rift-versus-duel', 'rift-duel-v0140'), ('47-rift-versus-result', 'rift-result-v0140'),
                                 ('48-rift-five-draft', 'rift-five-draft-v0140'), ('49-rift-five-split', 'rift-five-split-v0140')]:
    with Image.open(root / f'Artifacts/Smoke/{source_name}.png') as frame:
        frame.resize((1280, 720), Image.Resampling.LANCZOS).save(root / f'Docs/Images/{target_name}.png')
sheet = Image.new('RGB', (1440, 810))
count = len(captured)
for j, t in enumerate([0.5, 2.5, 4.5, 6.5, 8.5, 10.5, 12.5, 14.5, 17]):
    i = min(range(count), key=lambda n: abs(captured[n] - t))
    with Image.open(source / f'frame{i:04d}.png') as frame:
        frame = frame.resize((480, 270), Image.Resampling.LANCZOS)
        ImageDraw.Draw(frame).text((10, 246), f'{captured[i]:.3f}s', fill='white')
        sheet.paste(frame, (j % 3 * 480, j // 3 * 270))
sheet.save(root / 'Artifacts/rift-contact-v0140.jpg', quality=88)
report = json.loads((source / 'report.json').read_text(encoding='utf8'))
record = {'capturedFrames': len(captured), 'frames': len(frames), 'sourceFirstSeconds': times[0],
          'sourceLastSeconds': times[-1], 'encodedSeconds': sum(durations) / 1000,
          'gifBytes': output.stat().st_size, 'gifSHA256': hashlib.sha256(output.read_bytes()).hexdigest(),
          'source': 'Actual 1600x900 native player, every second frame plus final frame, 800x450 GIF; measured unscaled timestamps; no interpolated frames',
          'scenario': 'Three local co-op seats (Banana / Yueyue / Ali) driven by RiftFighterBot plans through the real CombatInput, real split cameras and normal clock. Diagnostic tunables shorten only the first storm grace and Round-1 wave cadence.',
          'result': report, 'limits': 'Capture count is not game FPS. AI-driven seats and automatic opening draft are a showcase, not manual co-op victory or physical controller acceptance.'}
(root / 'Docs/Validation/rift-preview-v0140.json').write_text(json.dumps(record, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
print(json.dumps(record, ensure_ascii=False))
