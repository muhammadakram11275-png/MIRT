from tempfile import TemporaryDirectory
from pathlib import Path
from work import create,verify

def reject(fn,*args):
    try:fn(*args)
    except (ValueError,FileExistsError):return
    raise AssertionError('Accepted invalid request')
with TemporaryDirectory() as base:
    p=Path(base)/'work'
    r=p.with_suffix('.mirtwork')
    p.write_bytes(b'abc')
    assert create(p,r)=='ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad'
    assert verify(p,r)==('',0)
    reject(create,p,r)
    p.write_bytes(b'abd')
    reject(verify,p,r)
    r.unlink()
    a='rmirt1'+'q'*33+'gtv7t3'
    reject(create,p,r,a[:-1]+'a','1')
    reject(create,p,r,a,'270000000.00000001')
    reject(create,p,r,a,'1e1')
    create(p,r,a,'0.10')
    assert verify(p,r)==(a,10000000)
    r.write_bytes(r.read_bytes()+b'extra')
    reject(verify,p,r)
print('Free and paid Work format checks passed.')
