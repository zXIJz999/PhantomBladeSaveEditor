"""Minimal reader for UE5 zen package files (name map + export data)."""
import struct

SUMMARY_SIZE = 60


def parse(path):
    data = open(path, "rb").read()
    fields = struct.unpack_from("<IIIIIIiiiii", data, 0)
    header_size = fields[1]
    pos = SUMMARY_SIZE
    count, _blob = struct.unpack_from("<II", data, pos)
    pos += 8 + 8 + 8 * count
    heads = []
    for _ in range(count):
        b0, b1 = data[pos], data[pos + 1]
        pos += 2
        heads.append((((b0 & 0x7F) << 8) | b1, b0 >> 7))
    names = []
    for length, wide in heads:
        if wide:
            names.append(data[pos:pos + length * 2].decode("utf16"))
            pos += length * 2
        else:
            names.append(data[pos:pos + length].decode("latin1"))
            pos += length
    return data, names, header_size


def export_data(path):
    data, names, header_size = parse(path)
    return names, data[header_size:]
