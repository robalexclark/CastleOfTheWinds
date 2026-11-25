; Static original-byte disassembly; Capstone 5.0.7, x86 16-bit. Not Ghidra decompilation.
; Source SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
; NE segment 18; original file offset 0x2f5fa; range 1088:1faa..203b inclusive.
; Raw bytes are unrelocated. Far-call operands may be NE chain links; resolved relocation comments are authoritative.
1088:1faa	1e	push ds
1088:1fab	58	pop ax
1088:1fac	90	nop 
1088:1fad	45	inc bp
1088:1fae	55	push bp
1088:1faf	8bec	mov bp, sp
1088:1fb1	1e	push ds
1088:1fb2	8ed8	mov ds, ax
1088:1fb4	83ec02	sub sp, 2
1088:1fb7	57	push di
1088:1fb8	56	push si
1088:1fb9	8b760e	mov si, word ptr [bp + 0xe]
1088:1fbc	817e0c0001	cmp word ptr [bp + 0xc], 0x100
1088:1fc1	7553	jne 0x2016
1088:1fc3	56	push si
1088:1fc4	b8f8ff	mov ax, 0xfff8
1088:1fc7	50	push ax
1088:1fc8	9ae91f0000	lcall 0, 0x1fe9 ; +1: USER::GETWINDOWWORD (ordinal 133)
1088:1fcd	8bf8	mov di, ax
1088:1fcf	8b460a	mov ax, word ptr [bp + 0xa]
1088:1fd2	2d0d00	sub ax, 0xd
1088:1fd5	7407	je 0x1fde
1088:1fd7	2d0e00	sub ax, 0xe
1088:1fda	741e	je 0x1ffa
1088:1fdc	eb38	jmp 0x2016
1088:1fde	57	push di
1088:1fdf	b81101	mov ax, 0x111
1088:1fe2	50	push ax
1088:1fe3	56	push si
1088:1fe4	b8f4ff	mov ax, 0xfff4
1088:1fe7	50	push ax
1088:1fe8	9a841d0000	lcall 0, 0x1d84 ; +1: USER::GETWINDOWWORD (ordinal 133)
1088:1fed	50	push ax
1088:1fee	2bc0	sub ax, ax
1088:1ff0	50	push ax
1088:1ff1	56	push si
1088:1ff2	9a05200000	lcall 0, 0x2005 ; +1: USER::POSTMESSAGE (ordinal 110)
1088:1ff7	eb1d	jmp 0x2016
1088:1ff9	90	nop 
1088:1ffa	57	push di
1088:1ffb	b81000	mov ax, 0x10
1088:1ffe	50	push ax
1088:1fff	2bc0	sub ax, ax
1088:2001	50	push ax
1088:2002	50	push ax
1088:2003	50	push ax
1088:2004	9ade070000	lcall 0, 0x7de ; +1: USER::POSTMESSAGE (ordinal 110)
1088:2009	ff36c04c	push word ptr [0x4cc0]
1088:200d	b80100	mov ax, 1
1088:2010	50	push ax
1088:2011	9a3a1c0000	lcall 0, 0x1c3a ; +1: USER::ENABLEWINDOW (ordinal 34)
1088:2016	ff365e4c	push word ptr [0x4c5e]
1088:201a	ff365c4c	push word ptr [0x4c5c]
1088:201e	56	push si
1088:201f	ff760c	push word ptr [bp + 0xc]
1088:2022	ff760a	push word ptr [bp + 0xa]
1088:2025	ff7608	push word ptr [bp + 8]
1088:2028	ff7606	push word ptr [bp + 6]
1088:202b	9affff0000	lcall 0, 0xffff ; +1: USER::CALLWINDOWPROC (ordinal 122)
1088:2030	5e	pop si
1088:2031	5f	pop di
1088:2032	4d	dec bp
1088:2033	4d	dec bp
1088:2034	8be5	mov sp, bp
1088:2036	1f	pop ds
1088:2037	5d	pop bp
1088:2038	4d	dec bp
1088:2039	ca0a00	retf 0xa
