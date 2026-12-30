#!/usr/bin/env python3
"""Пишет файлы Unity, которые держат проект вместе: .meta для всех ресурсов, список ресурсов GameAssets,
настройки выпуска, сцену. Идентификаторы считаются из путей, поэтому повторный запуск ничего не меняет.

    python3 tools/make-unity-assets.py          дописать недостающее и обновить GameAssets.asset
    python3 tools/make-unity-assets.py --check  только проверить, что все ссылки ведут к настоящим файлам

После первого открытия в редакторе Unity допишет в .meta поля по умолчанию: существующие .meta скрипт не трогает."""
import hashlib, json, os, re, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
HEAD = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
MONO = '''  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
'''

def full(p): return os.path.join(ROOT, p)
def read(p): return open(full(p), encoding='utf-8').read()

def write(p, text):
    if os.path.exists(full(p)) and read(p) == text: return
    os.makedirs(os.path.dirname(full(p)), exist_ok=True)
    with open(full(p), 'w', encoding='utf-8', newline='\n') as f: f.write(text)
    print('записан', p)

def guid(path):
    """Идентификатор из .meta, а для нового файла: из его пути."""
    if os.path.exists(full(path + '.meta')):
        return re.search(r'^guid: ([0-9a-f]{32})$', read(path + '.meta'), re.M).group(1)
    return hashlib.md5(('match3:' + path).encode()).hexdigest()

ART = json.load(open(full('tools/art.json'), encoding='utf-8'))
BY_FILE = {'Assets/Art/' + a['file']: (n, a) for n, a in ART.items() if n != 'flies'}

def texture_meta(path):
    name, a = BY_FILE.get(path, (None, None))
    sprite = a is not None
    l, t, r, b = [v * 3 for v in a['border']] if sprite else (0, 0, 0, 0)
    big = sprite and max(a['w'] + a['pad'][0] + a['pad'][2], a['h'] + a['pad'][1] + a['pad'][3]) * 3 > 2048
    size = 4096 if big else 2048
    def platform(target, over=0, fmt=-1):
        return f'''  - serializedVersion: 4
    buildTarget: {target}
    maxTextureSize: {size}
    resizeAlgorithm: 0
    textureFormat: {fmt}
    textureCompression: 2
    compressionQuality: 100
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: {over}
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
'''
    # ASTC 4x4 (48): почти без потерь на градиентах; иконки приложения не сжимаются
    return f'''TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {size}
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: {1 if sprite else 0}
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 300
  spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: {8 if sprite else 0}
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
{platform('DefaultTexturePlatform')}{platform('Android', 1 if sprite else 0, 48 if sprite else -1)}{platform('iPhone', 1 if sprite else 0, 48 if sprite else -1)}  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
'''

def audio_meta(path):
    music = path.endswith('/music.wav')
    return f'''AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {1 if music else 0}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: {1 if music else 2}
    quality: 0.7
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0
'''

def font_meta(path):
    family = os.path.basename(path)[:-4].replace('-', ' ')
    return f'''TrueTypeFontImporter:
  externalObjects: {{}}
  serializedVersion: 4
  fontSize: 32
  forceTextureCase: -2
  characterSpacing: 0
  characterPadding: 1
  includeFontData: 1
  fontNames:
  - {family}
  fallbackFontReferences: []
  customCharacters: 
  fontRenderingMode: 0
  ascentCalculationMode: 1
  useLegacyBoundsCalculation: 0
  shouldRoundAdvanceValue: 1
'''

SIMPLE = {
    '.cs': 'MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n',
    '.asmdef': 'AssemblyDefinitionImporter:\n  externalObjects: {}\n',
    '.json': 'TextScriptImporter:\n  externalObjects: {}\n',
    '.txt': 'TextScriptImporter:\n  externalObjects: {}\n',
    '.unity': 'DefaultImporter:\n  externalObjects: {}\n',
    '.asset': 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n',
}
TAIL = '  userData: \n  assetBundleName: \n  assetBundleVariant: \n'

def meta(path):
    if os.path.exists(full(path + '.meta')): return
    ext = os.path.splitext(path)[1]
    if os.path.isdir(full(path)): body = 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n' + TAIL
    elif ext == '.png': body = texture_meta(path) + TAIL
    elif ext == '.wav': body = audio_meta(path) + TAIL
    elif ext == '.ttf': body = font_meta(path) + TAIL
    else: body = SIMPLE[ext] + TAIL
    write(path + '.meta', f'fileFormatVersion: 2\nguid: {guid(path)}\n{body}')

def ref(path, file_id, kind=3): return f'{{fileID: {file_id}, guid: {guid(path)}, type: {kind}}}'
def script(name): return ref(f'Assets/Scripts/Game/{name}.cs', 11500000)
def num(v): return ('%g' % v)
def vec(*v): return '{' + ', '.join(f'{k}: {num(x)}' for k, x in zip('xyzw', v)) + '}'
def text(s): return '"' + ''.join(c if ord(c) < 128 else '\\u%04X' % ord(c) for c in s) + '"'

def game_assets():
    o = HEAD + '--- !u!114 &11400000\nMonoBehaviour:\n' + MONO + f'  m_GameObject: {{fileID: 0}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {script("GameAssets")}\n  m_Name: GameAssets\n  m_EditorClassIdentifier: \n  art:\n'
    for name, a in ART.items():
        if name == 'flies': continue
        o += f'''  - name: {name}
    sprite: {ref('Assets/Art/' + a['file'], 21300000)}
    size: {vec(a['w'], a['h'])}
    pad: {vec(*a['pad'])}
    at: {vec(a.get('x', 0), a.get('y', 0))}
    sliced: {1 if any(a['border']) else 0}
'''
    o += '  sounds:\n'
    for f in sorted(os.listdir(full('Assets/Audio'))):
        if f.endswith('.wav'): o += f"  - {ref('Assets/Audio/' + f, 8300000)}\n"
    for field, f in (('medium', 'Medium'), ('bold', 'Bold'), ('extraBold', 'ExtraBold'), ('black', 'Black')):
        o += f"  {field}: {ref(f'Assets/Fonts/Rubik-{f}.ttf', 12800000)}\n"
    o += f"  levels: {ref('Assets/Data/levels.json', 4900000)}\n  flies:\n"
    for fly in ART['flies']:
        o += f"  - seconds: {num(fly['seconds'])}\n    points:\n" + ''.join(f'    - {num(p)}\n' for p in fly['points'])
    return o

def game_settings():
    o = HEAD + '--- !u!114 &11400000\nMonoBehaviour:\n' + MONO + f'  m_GameObject: {{fileID: 0}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {script("GameSettings")}\n  m_Name: GameSettings\n  m_EditorClassIdentifier: \n'
    name = text("Tisha's Garden")
    return o + f'''  applicationId: com.example.triviryad
  productName: {name}
  companyName: {name}
  version: 1.0.0
  buildNumber: 1
  admobAndroidApp: ca-app-pub-3940256099942544~3347511713
  admobAndroidInterstitial: ca-app-pub-3940256099942544/1033173712
  admobAndroidRewarded: ca-app-pub-3940256099942544/5224354917
  admobIosApp: ca-app-pub-3940256099942544~1458002511
  admobIosInterstitial: ca-app-pub-3940256099942544/4411468910
  admobIosRewarded: ca-app-pub-3940256099942544/1712485313
  adFromLevel: 20
  adEveryLosses: 3
  privacyPolicyUrl: 
'''

def scene():
    def obj(i, name, comps, tag='Untagged'):
        return f'--- !u!1 &{i}\nGameObject:\n{MONO}  serializedVersion: 6\n  m_Component:\n' + ''.join(f'  - component: {{fileID: {c}}}\n' for c in comps) + f'  m_Layer: 0\n  m_Name: {name}\n  m_TagString: {tag}\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n'
    def transform(i, go, z=0):
        return f'--- !u!4 &{i}\nTransform:\n{MONO}  m_GameObject: {{fileID: {go}}}\n  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {{x: 0, y: 0, z: {z}}}\n  m_LocalScale: {{x: 1, y: 1, z: 1}}\n  m_ConstrainProportionsScale: 0\n  m_Children: []\n  m_Father: {{fileID: 0}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n'
    return HEAD + '''--- !u!29 &1
OcclusionCullingSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_OcclusionBakeSettings:
    smallestOccluder: 5
    smallestHole: 0.25
    backfaceThreshold: 100
  m_SceneGUID: 00000000000000000000000000000000
  m_OcclusionCullingData: {fileID: 0}
--- !u!104 &2
RenderSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 10
  m_Fog: 0
  m_AmbientSkyColor: {r: 0.2, g: 0.2, b: 0.2, a: 1}
  m_AmbientMode: 3
  m_SkyboxMaterial: {fileID: 0}
  m_Sun: {fileID: 0}
''' + obj(100, 'Main Camera', (101, 102, 103), 'MainCamera') + transform(101, 100, -10) + f'''--- !u!20 &102
Camera:
{MONO}  m_GameObject: {{fileID: 100}}
  m_Enabled: 1
  serializedVersion: 2
  m_ClearFlags: 2
  m_BackGroundColor: {{r: 0.49803922, g: 0.8156863, b: 0.9607843, a: 1}}
  m_projectionMatrixMode: 1
  m_NormalizedViewPortRect:
    serializedVersion: 2
    x: 0
    y: 0
    width: 1
    height: 1
  near clip plane: 0.3
  far clip plane: 100
  field of view: 60
  orthographic: 1
  orthographic size: 5
  m_Depth: -1
  m_CullingMask:
    serializedVersion: 2
    m_Bits: 0
  m_RenderingPath: -1
  m_TargetTexture: {{fileID: 0}}
  m_TargetDisplay: 0
  m_TargetEye: 3
  m_HDR: 0
  m_AllowMSAA: 0
  m_AllowDynamicResolution: 0
  m_ForceIntoRT: 0
  m_OcclusionCulling: 0
--- !u!81 &103
AudioListener:
{MONO}  m_GameObject: {{fileID: 100}}
  m_Enabled: 1
''' + obj(200, 'App', (201, 202)) + transform(201, 200) + f'''--- !u!114 &202
MonoBehaviour:
{MONO}  m_GameObject: {{fileID: 200}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {script('App')}
  m_Name: 
  m_EditorClassIdentifier: 
  assets: {ref('Assets/Settings/GameAssets.asset', 11400000, 2)}
  settings: {ref('Assets/Settings/GameSettings.asset', 11400000, 2)}
--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {{fileID: 101}}
  - {{fileID: 201}}
'''

def walk():
    for d, dirs, files in os.walk(full('Assets')):
        dirs[:] = sorted(x for x in dirs if not x.endswith('~') and not x.startswith('.'))
        for f in sorted(dirs + files):
            if not f.startswith('.'): yield os.path.relpath(os.path.join(d, f), ROOT).replace(os.sep, '/')

def check():
    errors, guids = [], {}
    paths = list(walk())
    for p in paths:
        if p.endswith('.meta'):
            if p[:-5] not in paths: errors.append(f'{p}: лишний, файла нет')
            g = guid(p[:-5])
            if g in guids: errors.append(f'{p}: тот же идентификатор, что у {guids[g]}')
            guids[g] = p[:-5]
        elif p + '.meta' not in paths: errors.append(f'{p}: нет .meta')
    builtin = {'0000000000000000e000000000000000', '0000000000000000f000000000000000', 'a187246822bbb47529482707f3e0eff8'}  # встроенные Unity и плагин AdMob
    kinds = {'21300000': '.png', '8300000': '.wav', '12800000': '.ttf', '4900000': '.json', '11500000': '.cs', '11400000': '.asset'}
    links = 0
    for p in paths + ['ProjectSettings/EditorBuildSettings.asset']:
        if not p.endswith(('.asset', '.unity', '.prefab')): continue
        for i, g in re.findall(r'fileID: (-?\d+), guid: ([0-9a-f]{32})', read(p)):
            links += 1
            if g in builtin: continue
            if g not in guids: errors.append(f'{p}: ссылка на неизвестный файл {g}')
            elif i in kinds and not guids[g].endswith(kinds[i]): errors.append(f'{p}: {guids[g]} не того вида')
        text_ = read(p)
        if p.endswith('.unity'):
            ids = set(re.findall(r'^--- !u!\d+ &(\d+)', text_, re.M))
            for i in re.findall(r'\{fileID: (\d+)\}', text_):
                if i != '0' and i not in ids: errors.append(f'{p}: нет объекта {i}')
    build = read('ProjectSettings/EditorBuildSettings.asset')
    for scene_path, g in re.findall(r'path: (\S+)\n\s+guid: ([0-9a-f]{32})', build):
        if guids.get(g) != scene_path: errors.append(f'сборка: сцена {scene_path} не найдена')
    names = {n for n in ART if n != 'flies'}
    used = set()
    for p in paths:
        if p.startswith('Assets/Scripts/Game/') and p.endswith('.cs'): used |= set(re.findall(r'"([a-z0-9_]+)"', read(p)))
    print(f'Файлов с .meta: {len(guids)}, ссылок: {links}, картинок: {len(names)}')
    for e in errors: print('ОШИБКА', e)
    return 1 if errors else 0

if __name__ == '__main__':
    if '--check' not in sys.argv:
        for p in list(walk()):
            if not p.endswith('.meta'): meta(p)
        write('Assets/Settings/GameAssets.asset', game_assets())
        if not os.path.exists(full('Assets/Settings/GameSettings.asset')): write('Assets/Settings/GameSettings.asset', game_settings())
        if not os.path.exists(full('Assets/Scenes/Main.unity')): write('Assets/Scenes/Main.unity', scene())
        for p in list(walk()):
            if not p.endswith('.meta'): meta(p)
        write('ProjectSettings/EditorBuildSettings.asset', HEAD + f'''--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
  - enabled: 1
    path: Assets/Scenes/Main.unity
    guid: {guid('Assets/Scenes/Main.unity')}
  m_configObjects: {{}}
''')
    sys.exit(check())
