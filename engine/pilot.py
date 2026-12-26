"""Story Pilot. Local JSON requests from the Windows interface, no network service."""
import sys, json, re, zipfile, io, hashlib, os
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import missiongraph as graph, missions, money, platforms, xboxsave as x, featurelib as fl

class Problem(Exception):
    pass

def folder_entries(path):
    """Read story containers only, without modifying or unpacking the selected tree."""
    def regular(p):
        return not p.is_symlink() and not p.is_junction()
    def versions(folder):
        # A specific version folder means exactly that version.
        if (folder/'0').is_file():
            return [folder]
        dirs = [d for d in folder.iterdir() if platforms.VERSION_RE.fullmatch(d.name)
                and regular(d) and d.is_dir()]
        dirs.sort(key=lambda d: int(d.name[1:]), reverse=True)
        for d in dirs:
            manifest = d/'manifest'
            if (regular(manifest) and manifest.is_file() and manifest.stat().st_size <= 65536
                    and platforms.parse_manifest(manifest.read_bytes())):
                return [d]
        return [d for d in dirs if (d/'0').is_file()][:1]
    direct = versions(path)
    folders = [direct] if direct else []
    if not direct:
        # Accept the title directory, saves, either profile level, or a single SARC folder.
        roots = [path]
        for depth in range(6):
            children = []
            for root in roots:
                for d in root.iterdir():
                    if not regular(d) or not d.is_dir():
                        continue
                    if re.fullmatch(r'SARC[0-9]{4}(?:~[0-9a-f]+)?', d.name, re.I):
                        folders.append(versions(d))
                    elif (d.name.lower() in ('data','7952987a','saves') or
                          re.fullmatch(r'[0-9a-f]{16}|[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}', d.name, re.I)):
                        children.append(d)
                    if len(children)+len(folders)>256:
                        raise Problem('Choose one player profile or story slot folder.')
            roots = children
    entries={}
    total=0
    for group in folders:
        if not group:
            continue
        file=group[0]/'0'
        if not regular(file) or not file.is_file() or file.stat().st_size > x.MAX_FILE:
            continue
        try:
            raw=file.read_bytes()
            if not raw.startswith(b'ASAV'):
                continue
            h=x.parse_header(raw)
            x.check_story_header(h, len(raw))
        except (OSError,x.XboxSaveError):
            continue
        if h.slot in entries and entries[h.slot]!=raw:
            raise Problem('Several profiles contain the same slot. Choose one profile folder.')
        total+=len(raw)
        if total>platforms.MAX_UPLOAD:
            raise Problem('Choose a smaller folder or one story slot.')
        entries[h.slot]=raw
    if not entries:
        raise Problem('No PC story saves found. Choose the saves folder, a SARC slot, or its version folder containing 0.')
    return dict(sorted(entries.items(), key=lambda item:x.parse_header(item[1]).time,reverse=True))


def read_entries(path):
    if path.is_dir():
        return folder_entries(path)
    if not path.is_file() or path.stat().st_size > platforms.MAX_UPLOAD:
        raise Problem('Choose a save file or a smaller backup ZIP.')
    data = path.read_bytes()
    if data.startswith(b'JSAV'):
        x.check_jsav(data)
        return {'JSAV':data}
    if data.startswith(b'ASAV'):
        h = x.parse_header(data)
        x.check_story_header(h, len(data))
        return {h.slot:data}
    if data.startswith(b'PK'):
        z, members = platforms.zip_members(data)
        with z:
            profile = platforms.read_profile(z, members)
            found = {r['slot']: r['asav'] for r in platforms.profile_saves(profile) if r['asav']}
            if found:
                return found
    raise Problem('Choose the file named 0 in a story slot, a PC slot or profile ZIP, an ASAV, or a decrypted JSAV.')

def keyfile(req):
    if req.get('keys'):
        return Path(req['keys'])
    return Path(os.environ.get('LOCALAPPDATA', str(Path.home()/'AppData/Local')))/'SaveGarage'/'xbox'/'keys.json'

def mission_list():
        ids = graph.catalog()
        choices = [dict(id=m['id'],label='Ch. %d    %s'%(m['chapter'],m['title']))
                   for m in missions.MISSIONS if not m['optional'] and m['id'] in ids]
        return choices

def process(req):
    if req.get('action')=='check':
        return dict(missions=mission_list())
    path = Path(req['path'])
    entries = read_entries(path)
    if req['action'] == 'open':
        names = []
        for slot,raw in entries.items():
            label = 'Decrypted save' if slot=='JSAV' else x.parse_header(raw).title
            names.append(dict(id=slot, label=slot+'  /  '+label))
        choices = mission_list()
        if not choices:
            raise Problem('Mission data is missing. Keep the engine and runtime folders beside Story Pilot.')
        return dict(slots=names, missions=choices, needsKeys='JSAV' not in entries and not keyfile(req).is_file())
    slot = req['slot']
    if slot not in entries:
        raise Problem('The selected slot has changed. Open the folder again.')
    raw = entries[slot]
    tag = hashlib.sha256(raw).hexdigest()
    if slot=='JSAV':
        data=raw
    else:
        f=keyfile(req)
        if not f.is_file() or f.stat().st_size>65536:
            raise Problem('Select your existing keys.json using Keys. It stays on this computer.')
        keys=x.parse_keys(f.read_bytes())
        data,h=x.decode(raw,keys)
    prison=graph.prison_source(data)
    if req['action']=='inspect':
        return dict(prison=prison,tag=tag,offers=', '.join(missions.BY_ID[k]['title'] for k in graph.offers(data)) or 'No mapped offers')
    if req['action']!='edit' or req['tag']!=tag:
        raise Problem('The input has changed. Open it again before editing.')
    mid=req['mission']
    rescue=prison and mid not in ('int_prolo','int_chase')
    if rescue and not req.get('recovery'):
        raise Problem('Review the prologue recovery warning and confirm again.')
    edit=graph.recover if rescue else graph.apply
    out,menu,direction=edit(data,mid)
    out=money.repad(out)
    x.check_jsav(out)
    if mid not in graph.offers(out) or any(fl.Save(out).text(k)!=fl.Save(data).text(k) for k in (fl.INVENTORY,money.SEC_LEDGER)):
        raise Problem('Verification failed. No file was written.')
    if slot=='JSAV':
        result=out
    else:
        dest=req['dest']
        if dest not in ['SARC%04d'%i for i in range(1,15)]:
            raise Problem('Choose a manual slot from 1 to 14.')
        word=menu['list']
        if not menu.get('recovered'):
            word |= h.list_param & (0x3ffff if menu.get('preserveIndex') else 0x300ff)
        template=platforms.make_header(dest,menu['title'],percent=menu['percent'],list_param=word)
        blob=platforms.make_asav(out,keys,dest,x.XBOX,template=template,title=menu['title'])
        blob=platforms.newest(blob,out,keys)
        result,_=platforms.slot_folder_zip(blob,dest,out,keys)
        with zipfile.ZipFile(io.BytesIO(result)) as z:
            n=next(n for n in z.namelist() if n.endswith('/0'))
            saved=z.read(n)
            checked,head=x.decode(saved,keys)
            if checked!=out or head.slot!=dest or head.list_param!=word or not x.check_save_game_header(z.read(n[:-1]+'1'),saved):
                raise Problem('Export verification failed. No file was written.')
    target=Path(req['output'])
    if target.suffix.lower()!=('.jsav' if slot=='JSAV' else '.zip'):
        raise Problem('Use the suggested output extension.')
    with target.open('xb') as f:
        f.write(result)
    return dict(title=menu['title'],direction=direction,output=str(target))

if __name__=='__main__':
    try:
        answer=process(json.loads(sys.stdin.buffer.read().decode('utf-8-sig')))
    except FileExistsError:
        answer=dict(error='That file already exists. Choose a new name to keep the original safe.')
    except Problem as exc:
        answer=dict(error=str(exc))
    except (x.XboxSaveError, platforms.PlatformError, money.SaveError) as exc:
        answer=dict(error=str(getattr(exc,'detail',None) or getattr(exc,'code',None) or exc)[:300])
    except Exception as exc:
        answer=dict(error='Could not process this file. Check the format and output folder. '+type(exc).__name__)
    print(json.dumps(answer,ensure_ascii=True))

