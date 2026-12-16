#!/usr/bin/env python3
"""Local cross-platform MIRT Work file receipts. No network or wallet access."""
from pathlib import Path
import argparse, hashlib, re, sys
from decimal import Decimal

def valid_address(a):
    if not re.fullmatch(r'(mirt|rmirt|tmirt4?|smirt)1q[023456789acdefghjklmnpqrstuvwxyz]{38}',a):
        return False
    h,d=a.split('1')
    alphabet='qpzry9x8gf2tvdw0s3jn54khce6mua7l'
    if any(c not in alphabet for c in d):return False
    x=1
    for v in [ord(c)>>5 for c in h]+[0]+[ord(c)&31 for c in h]+[alphabet.index(c) for c in d]:
        top=x>>25
        x=((x&33554431)<<5)^v
        for i,g in enumerate((0x3b6a57b2,0x26508e6d,0x1ea119fa,0x3d4233dd,0x2a1462b3)):
            if top>>i&1:x^=g
    return x==1

def validate(address,atoms):
    if not ((not address and atoms==0) or (0<atoms<=27000000000000000 and valid_address(address))):
        raise ValueError('Expected a v0 MIRT P2WPKH address and a positive amount, or neither.')

def digest(file):
    if not file.is_file():raise ValueError('Select a regular file')
    with file.open('rb') as f:
        n=file.stat().st_size
        h=hashlib.sha256()
        for chunk in iter(lambda:f.read(1048576),b''):h.update(chunk)
        if n!=f.tell() or file.stat().st_size!=n:raise ValueError('File changed')
        return h.hexdigest(),n

def create(file,receipt,address='',amount='0'):
    if not re.fullmatch(r'[0-9]{1,9}(?:\.[0-9]{1,8})?',amount):raise ValueError('Invalid amount')
    atoms=int(Decimal(amount)*100000000)
    validate(address,atoms)
    h,n=digest(file)
    with receipt.open('xb') as f:
        f.write(f'MIRT-WORK/1\nsha256={h}\nbytes={n}\naddress={address}\natoms={atoms}\n'.encode('ascii'))
    return h

def verify(file,receipt):
    if not receipt.is_file():raise ValueError('Select a regular receipt')
    with receipt.open('rb') as f:raw=f.read(513)
    m=re.fullmatch(rb'MIRT-WORK/1\nsha256=([0-9a-f]{64})\nbytes=(0|[1-9][0-9]{0,18})\naddress=([a-z0-9]{0,90})\natoms=(0|[1-9][0-9]{0,16})\n',raw)
    if not m:raise ValueError('Malformed receipt')
    h,n,a,atoms=m.groups()
    a=a.decode();atoms=int(atoms);validate(a,atoms)
    if int(n)>2**63-1 or digest(file)!=(h.decode(),int(n)):raise ValueError('File differs')
    return a,atoms

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    actions=p.add_subparsers(dest='action',required=True)
    new=actions.add_parser('create')
    new.add_argument('--address',default='')
    new.add_argument('--amount',default='0')
    for action in (new,actions.add_parser('verify')):
        action.add_argument('file',type=Path)
        action.add_argument('receipt',type=Path)
    args=p.parse_args()
    try:
        if args.action=='create':print(create(args.file,args.receipt,args.address,args.amount))
        else:
            addr,amount=verify(args.file,args.receipt)
            print('File matches. Check the sender separately.')
            if addr:print('Unsigned request',Decimal(amount)/100000000,'MIRT to',addr)
    except (OSError,ValueError) as ex:
        print(str(ex),file=sys.stderr);sys.exit(1)
