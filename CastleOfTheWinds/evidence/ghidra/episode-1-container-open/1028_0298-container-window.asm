; Original supplied CASTLE1.EXE SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
; NE segment 6; original file backing 0x14278..0x143cd.
; Original on-disk instructions. Far-call segment operands retain NE relocation placeholders;
; canonical callee names require the NE relocation table (not raw operand values).
0298: 1e                       push ds
0299: 58                       pop ax
029a: 90                       nop 
029b: 45                       inc bp
029c: 55                       push bp
029d: 8bec                     mov bp, sp
029f: 1e                       push ds
02a0: 8ed8                     mov ds, ax
02a2: 83ec0c                   sub sp, 0xc
02a5: 57                       push di
02a6: 56                       push si
02a7: a1bc4c                   mov ax, word ptr [0x4cbc]
02aa: 8946fc                   mov word ptr [bp - 4], ax
02ad: ff36884d                 push word ptr [0x4d88]
02b1: 8d46f4                   lea ax, [bp - 0xc]
02b4: 16                       push ss
02b5: 50                       push ax
02b6: 9affff0000               lcall 0, 0xffff
02bb: b8ec00                   mov ax, 0xec
02be: 1e                       push ds
02bf: 50                       push ax
02c0: 1e                       push ds
02c1: ff760a                   push word ptr [bp + 0xa]
02c4: 2bc0                     sub ax, ax
02c6: baec46                   mov dx, 0x46ec
02c9: 52                       push dx
02ca: 50                       push ax
02cb: a1ce01                   mov ax, word ptr [0x1ce]
02ce: 8bc8                     mov cx, ax
02d0: d1e0                     shl ax, 1
02d2: d1e0                     shl ax, 1
02d4: 03c1                     add ax, cx
02d6: 0346f4                   add ax, word ptr [bp - 0xc]
02d9: 50                       push ax
02da: 8bc8                     mov cx, ax
02dc: 8b46fa                   mov ax, word ptr [bp - 6]
02df: 8b1ebc4c                 mov bx, word ptr [0x4cbc]
02e3: 8d7701                   lea si, [bx + 1]
02e6: 99                       cdq 
02e7: f7fe                     idiv si
02e9: 8bf0                     mov si, ax
02eb: f76efc                   imul word ptr [bp - 4]
02ee: 50                       push ax
02ef: 2b4ef8                   sub cx, word ptr [bp - 8]
02f2: f7d9                     neg cx
02f4: 51                       push cx
02f5: 56                       push si
02f6: ff36884d                 push word ptr [0x4d88]
02fa: 53                       push bx
02fb: ff36283d                 push word ptr [0x3d28]
02ff: 2bc0                     sub ax, ax
0301: 50                       push ax
0302: 50                       push ax
0303: 9affff0000               lcall 0, 0xffff
0308: 8bf8                     mov di, ax
030a: 0bff                     or di, di
030c: 7503                     jne 0x311
030e: e9d300                   jmp 0x3e4
0311: 57                       push di
0312: b80200                   mov ax, 2
0315: 50                       push ax
0316: 2bc0                     sub ax, ax
0318: 50                       push ax
0319: 9affff0000               lcall 0, 0xffff
031e: b81100                   mov ax, 0x11
0321: f76efc                   imul word ptr [bp - 4]
0324: 8bf0                     mov si, ax
0326: 81c6604b                 add si, 0x4b60
032a: 8b4608                   mov ax, word ptr [bp + 8]
032d: 89440f                   mov word ptr [si + 0xf], ax
0330: 8a4c0b                   mov cl, byte ptr [si + 0xb]
0333: 324e06                   xor cl, byte ptr [bp + 6]
0336: 83e101                   and cx, 1
0339: 314c0b                   xor word ptr [si + 0xb], cx
033c: 0bc0                     or ax, ax
033e: 7412                     je 0x352
0340: 8b5e08                   mov bx, word ptr [bp + 8]
0343: 8b1f                     mov bx, word ptr [bx]
0345: 837f2400                 cmp word ptr [bx + 0x24], 0
0349: 7407                     je 0x352
034b: c7440d0000               mov word ptr [si + 0xd], 0
0350: eb05                     jmp 0x357
0352: c7440dffff               mov word ptr [si + 0xd], 0xffff
0357: 57                       push di
0358: 2bc0                     sub ax, ax
035a: 50                       push ax
035b: 9affff0000               lcall 0, 0xffff
0360: 8bf0                     mov si, ax
0362: 837e0600                 cmp word ptr [bp + 6], 0
0366: 7416                     je 0x37e
0368: 56                       push si
0369: b860f0                   mov ax, 0xf060
036c: 50                       push ax
036d: 2bc0                     sub ax, ax
036f: 50                       push ax
0370: 50                       push ax
0371: 50                       push ax
0372: b80002                   mov ax, 0x200
0375: 50                       push ax
0376: 9affff0000               lcall 0, 0xffff
037b: eb14                     jmp 0x391
037d: 90                       nop 
037e: 56                       push si
037f: b860f0                   mov ax, 0xf060
0382: 50                       push ax
0383: 2bc9                     sub cx, cx
0385: 51                       push cx
0386: 50                       push ax
0387: b8a202                   mov ax, 0x2a2
038a: 1e                       push ds
038b: 50                       push ax
038c: 9affff0000               lcall 0, 0xffff
0391: ff76fc                   push word ptr [bp - 4]
0394: 9acc1aa003               lcall 0x3a0, 0x1acc
0399: 57                       push di
039a: 2bc0                     sub ax, ax
039c: 50                       push ax
039d: 9a040affff               lcall 0xffff, 0xa04
03a2: 893ee00c                 mov word ptr [0xce0], di
03a6: 57                       push di
03a7: 2bc0                     sub ax, ax
03a9: 50                       push ax
03aa: 2bc9                     sub cx, cx
03ac: 51                       push cx
03ad: 51                       push cx
03ae: 51                       push cx
03af: 51                       push cx
03b0: b95300                   mov cx, 0x53
03b3: 51                       push cx
03b4: 9a8d040000               lcall 0, 0x48d
03b9: 57                       push di
03ba: 9affff0000               lcall 0, 0xffff
03bf: 8b5e08                   mov bx, word ptr [bp + 8]
03c2: 8b1f                     mov bx, word ptr [bx]
03c4: f6470808                 test byte ptr [bx + 8], 8
03c8: 741a                     je 0x3e4
03ca: ff36884d                 push word ptr [0x4d88]
03ce: b80600                   mov ax, 6
03d1: 50                       push ax
03d2: b80100                   mov ax, 1
03d5: 50                       push ax
03d6: 9aee1affff               lcall 0xffff, 0x1aee
03db: 8b5e08                   mov bx, word ptr [bp + 8]
03de: 8b1f                     mov bx, word ptr [bx]
03e0: 806708f7                 and byte ptr [bx + 8], 0xf7
03e4: 5e                       pop si
03e5: 5f                       pop di
03e6: 4d                       dec bp
03e7: 4d                       dec bp
03e8: 8be5                     mov sp, bp
03ea: 1f                       pop ds
03eb: 5d                       pop bp
03ec: 4d                       dec bp
