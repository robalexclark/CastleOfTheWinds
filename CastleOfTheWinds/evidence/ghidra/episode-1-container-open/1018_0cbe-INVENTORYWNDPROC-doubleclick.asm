; Original supplied CASTLE1.EXE SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
; NE segment 4; original file backing 0x11c9e..0x11d3d.
; Original on-disk instructions. Far-call segment operands retain NE relocation placeholders;
; canonical callee names require the NE relocation table (not raw operand values).
0cbe: 8b760e                   mov si, word ptr [bp + 0xe]
0cc1: 56                       push si
0cc2: 9aaa080000               lcall 0, 0x8aa
0cc7: 0bc0                     or ax, ax
0cc9: 7403                     je 0xcce
0ccb: e98801                   jmp 0xe56
0cce: 833ebc4c08               cmp word ptr [0x4cbc], 8
0cd3: 7d75                     jge 0xd4a
0cd5: 8b4606                   mov ax, word ptr [bp + 6]
0cd8: 8b5608                   mov dx, word ptr [bp + 8]
0cdb: 8946d2                   mov word ptr [bp - 0x2e], ax
0cde: 8956d4                   mov word ptr [bp - 0x2c], dx
0ce1: 52                       push dx
0ce2: 50                       push ax
0ce3: 9a2e0c170d               lcall 0xd17, 0xc2e
0ce8: 8bf8                     mov di, ax
0cea: 83ffff                   cmp di, -1
0ced: 7503                     jne 0xcf2
0cef: e95f01                   jmp 0xe51
0cf2: d1e7                     shl di, 1
0cf4: d1e7                     shl di, 1
0cf6: 03f8                     add di, ax
0cf8: 8b1eea4d                 mov bx, word ptr [0x4dea]
0cfc: 8b1f                     mov bx, word ptr [bx]
0cfe: 8b712b                   mov si, word ptr [bx + di + 0x2b]
0d01: 0bf6                     or si, si
0d03: 7503                     jne 0xd08
0d05: e94901                   jmp 0xe51
0d08: 8b1c                     mov bx, word ptr [si]
0d0a: f6470980                 test byte ptr [bx + 9], 0x80
0d0e: 7503                     jne 0xd13
0d10: e93e01                   jmp 0xe51
0d13: 56                       push si
0d14: 9aac0c7e0d               lcall 0xd7e, 0xcac
0d19: 8bf8                     mov di, ax
0d1b: 83ffff                   cmp di, -1
0d1e: 7526                     jne 0xd46
0d20: 56                       push si
0d21: 8d8646fe                 lea ax, [bp - 0x1ba]
0d25: 50                       push ax
0d26: 2bc9                     sub cx, cx
0d28: 51                       push cx
0d29: 51                       push cx
0d2a: 9a08085901               lcall 0x159, 0x808
0d2f: 8d8646fe                 lea ax, [bp - 0x1ba]
0d33: 50                       push ax
0d34: 56                       push si
0d35: 2bc0                     sub ax, ax
0d37: 50                       push ax
0d38: 9a9802400d               lcall 0xd40, 0x298
0d3d: 9a0000d10d               lcall 0xdd1, 0
0d42: e90c01                   jmp 0xe51
0d45: 90                       nop 
0d46: 57                       push di
0d47: e9b6f7                   jmp 0x500
0d4a: 56                       push si
0d4b: b80404                   mov ax, 0x404
0d4e: 50                       push ax
0d4f: b85701                   mov ax, 0x157
0d52: 50                       push ax
0d53: 2bc0                     sub ax, ax
0d55: 50                       push ax
0d56: 9a721dffff               lcall 0xffff, 0x1d72
0d5b: e9f300                   jmp 0xe51
