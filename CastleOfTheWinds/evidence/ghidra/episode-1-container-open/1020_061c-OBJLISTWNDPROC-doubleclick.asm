; Original supplied CASTLE1.EXE SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
; NE segment 5; original file backing 0x1278c..0x12861.
; Original on-disk instructions. Far-call segment operands retain NE relocation placeholders;
; canonical callee names require the NE relocation table (not raw operand values).
061c: 8b760e                   mov si, word ptr [bp + 0xe]
061f: 56                       push si
0620: 9a03070000               lcall 0, 0x703
0625: 0bc0                     or ax, ax
0627: 7403                     je 0x62c
0629: e9bcfd                   jmp 0x3e8
062c: 833e980004               cmp word ptr [0x98], 4
0631: 74db                     je 0x60e
0633: 56                       push si
0634: 50                       push ax
0635: 9a4a070000               lcall 0, 0x74a
063a: 8bf8                     mov di, ax
063c: 56                       push si
063d: ff7608                   push word ptr [bp + 8]
0640: ff7606                   push word ptr [bp + 6]
0643: 0e                       push cs
0644: e86d05                   call 0xbb4
0647: 8946f0                   mov word ptr [bp - 0x10], ax
064a: 40                       inc ax
064b: 7503                     jne 0x650
064d: e90402                   jmp 0x854
0650: 8bc7                     mov ax, di
0652: b91100                   mov cx, 0x11
0655: f7e9                     imul cx
0657: 8bd8                     mov bx, ax
0659: 899e2cff                 mov word ptr [bp - 0xd4], bx
065d: 8b9f6f4b                 mov bx, word ptr [bx + 0x4b6f]
0661: 8b07                     mov ax, word ptr [bx]
0663: 8b5ef0                   mov bx, word ptr [bp - 0x10]
0666: 8bcb                     mov cx, bx
0668: d1e3                     shl bx, 1
066a: d1e3                     shl bx, 1
066c: 03d9                     add bx, cx
066e: 03d8                     add bx, ax
0670: 8b772b                   mov si, word ptr [bx + 0x2b]
0673: 0bf6                     or si, si
0675: 7503                     jne 0x67a
0677: e9da01                   jmp 0x854
067a: 8b1c                     mov bx, word ptr [si]
067c: f6470980                 test byte ptr [bx + 9], 0x80
0680: 7503                     jne 0x685
0682: e9cf01                   jmp 0x854
0685: 833eae05ff               cmp word ptr [0x5ae], -1
068a: 740e                     je 0x69a
068c: 8b9e2cff                 mov bx, word ptr [bp - 0xd4]
0690: f6876b4b01               test byte ptr [bx + 0x4b6b], 1
0695: 7403                     je 0x69a
0697: e9ba01                   jmp 0x854
069a: 56                       push si
069b: 0e                       push cs
069c: e80d06                   call 0xcac
069f: 8bf8                     mov di, ax
06a1: 83ffff                   cmp di, -1
06a4: 7544                     jne 0x6ea
06a6: 833ebc4c08               cmp word ptr [0x4cbc], 8
06ab: 7d25                     jge 0x6d2
06ad: 56                       push si
06ae: 8d862eff                 lea ax, [bp - 0xd2]
06b2: 50                       push ax
06b3: 2bc9                     sub cx, cx
06b5: 51                       push cx
06b6: 51                       push cx
06b7: 9a08083403               lcall 0x334, 0x808
06bc: 8d862eff                 lea ax, [bp - 0xd2]
06c0: 50                       push ax
06c1: 56                       push si
06c2: 2bc0                     sub ax, ax
06c4: 50                       push ax
06c5: 9a9802cd06               lcall 0x6cd, 0x298
06ca: 9a0000bb00               lcall 0xbb, 0
06cf: e98201                   jmp 0x854
06d2: ff36884d                 push word ptr [0x4d88]
06d6: b80404                   mov ax, 0x404
06d9: 50                       push ax
06da: b85701                   mov ax, 0x157
06dd: 50                       push ax
06de: 2bc0                     sub ax, ax
06e0: 50                       push ax
06e1: 9a721dffff               lcall 0xffff, 0x1d72
06e6: e96b01                   jmp 0x854
06e9: 90                       nop 
06ea: 57                       push di
06eb: 0e                       push cs
06ec: e88b01                   call 0x87a
06ef: e96201                   jmp 0x854
