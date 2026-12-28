"""Run from the root of the shared project, after Git LFS checkout."""
import json
from pathlib import Path
from hashlib import sha256

base = Path('Assets/Resources')
read = lambda name: json.loads((base / (name + '.json')).read_text(encoding='utf-8-sig'))
catalog = read('Bloom')
items = read('Portraits')['items']
schedule = read('AlbumRewards')
assert not schedule['full']
assert len(items) == len(set(p['sha256'] for p in items)) == 60
files = set(Path('Assets/StreamingAssets').rglob('*.png'))
assert len(files) == 60
thumbs = {t.stem for t in (base / 'Art/Thumbs').glob('*.bytes')}
assert thumbs == {p['id'] for p in items}
assert len(schedule['levels']) == len(catalog['levels']) == 288
found = {}
for level, (entry, board) in enumerate(zip(schedule['levels'], catalog['levels'])):
    assert entry['level'] == level and entry['who'] == board['fairy']
    person = catalog['people'][entry['who']]
    if person['unlock'] == level:
        assert entry['id'] == 'hero' + str(entry['who'])
    for key in [entry['id'], *entry['bonus']]:
        if key in thumbs:
            assert key not in found
            found[key] = level
        else:
            assert (base / 'Art' / (key + '.bytes')).is_file()
assert found.keys() == thumbs
for p in items:
    master = Path('Assets/StreamingAssets/Portraits') / p['name'] / (p['id'] + '.png')
    assert master in files and sha256(master.read_bytes()).hexdigest() == p['sha256']
    assert found[p['id']] > catalog['people'][p['who']]['unlock']
for i, grid in enumerate(read('Pearls')['grids']):
    assert len(grid['cells']) == 36 * 4
    assert (base / 'Art' / f'pearl{i}.bytes').is_file()
assert (base / 'Art/storm.bytes').is_file()
assert not any(Path('.').rglob('*.jks')) and not Path('key.properties').exists()
for who in range(27):
    for line in range(3):
        assert (base / 'Voices' / f'v{who}_{line}.mp3').is_file()
print('Team edition PASS: 27 characters, 60 prints, 288 levels, 81 voice cues, 4 themes')
