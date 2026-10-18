# -*- coding: utf-8 -*-
"""路线 Y 通用补丁工具：探测编码/EOL -> 断言唯一命中 -> 按原编码与 EOL 回写 -> 回读校验。

用法：被 import，或直接运行做单文件补丁。
关键：内部统一用 \n 做匹配，写回时还原原 EOL（CRLF/LF）。
"""
import os

def read_any(path):
    raw = open(path, 'rb').read()
    bom = raw.startswith(b'\xef\xbb\xbf')
    enc = None
    # 注意：bom=True 时必须用 utf-8-sig 剥 BOM；bom=False 时必须用 utf-8，
    # 否则 utf-8-sig 会在回写时凭空加上 BOM（曾踩坑）。
    if bom:
        try:
            raw.decode('utf-8-sig'); enc = 'utf-8-sig'
        except UnicodeDecodeError:
            enc = None
    else:
        for e in ('utf-8', 'gb18030'):
            try:
                raw.decode(e); enc = e
                break
            except UnicodeDecodeError:
                continue
    if enc is None:
        raise RuntimeError('无法解码: ' + path)
    crlf = raw.count(b'\r\n') > 0
    text = raw.decode(enc)
    if crlf:
        text = text.replace('\r\n', '\n')
    return text, enc, bom, crlf

def write_back(path, text, enc, bom, crlf):
    data = text
    if crlf:
        data = data.replace('\n', '\r\n')
    # 关键：必须按 read_any 探到的**原编码**回写，绝不能用 utf-8。
    # 曾踩坑：无条件 encode('utf-8') 会把 GB18030 文件整体静默转码成 UTF-8
    # （内容语义不变，但编码漂移，违反工程实况且无人察觉）。
    # utf-8-sig 只是"带 BOM 的 utf-8"的读取别名，编码时用 utf-8 本体。
    out_enc = 'utf-8' if enc == 'utf-8-sig' else enc
    b = data.encode(out_enc)
    # 剥掉文本自带的 BOM（若原文件正文里带了），再按 bom 标志统一决定
    if b.startswith(b'\xef\xbb\xbf'):
        b = b[3:]
    if bom:
        b = b'\xef\xbb\xbf' + b
    with open(path, 'wb') as f:
        f.write(b)

def patch(path, edits, verbose=True):
    text, enc, bom, crlf = read_any(path)
    for tag, old, new in edits:
        n = text.count(old)
        if n != 1:
            raise AssertionError('[%s] expect 1 hit, got %d  (%s)' % (tag, n, path))
        text = text.replace(old, new, 1)
    write_back(path, text, enc, bom, crlf)
    back, enc2, bom2, crlf2 = read_any(path)
    if '\ufffd' in back:
        raise AssertionError('U+FFFD 出现在 ' + path)
    for tag, old, new in edits:
        if new not in back:
            raise AssertionError('[%s] 回读缺失 (%s)' % (tag, path))
    if verbose:
        # size 用**盘上真实字节数**，不要用 back.encode(enc) ——
        # 那样对转码后的文件会算出误导性的数字，掩盖编码漂移。
        real_size = os.path.getsize(path)
        print('%-30s enc=%-8s bom=%-5s crlf=%-5s fffd=0 braces %d/%d paren %d/%d size=%d' % (
            os.path.basename(path), enc, bom, crlf,
            back.count('{'), back.count('}'),
            back.count('('), back.count(')'),
            real_size))
    return back
