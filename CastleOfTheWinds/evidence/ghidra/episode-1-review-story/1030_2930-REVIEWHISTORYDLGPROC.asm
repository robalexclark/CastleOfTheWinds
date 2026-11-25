; Static original-byte disassembly; Capstone 5.0.7, x86 16-bit. Not Ghidra decompilation.
; Source SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
; NE segment 7; original file offset 0x17fb0; range 1030:2930..2a3f inclusive.
; Raw bytes are unrelocated. Far-call operands may be NE chain links; resolved relocation comments are authoritative.
1030:2930	1e	push ds
1030:2931	58	pop ax
1030:2932	90	nop 
1030:2933	45	inc bp
1030:2934	55	push bp
1030:2935	8bec	mov bp, sp
1030:2937	1e	push ds
1030:2938	8ed8	mov ds, ax
1030:293a	83ec52	sub sp, 0x52
1030:293d	57	push di
1030:293e	56	push si
1030:293f	8b460c	mov ax, word ptr [bp + 0xc]
1030:2942	2d1001	sub ax, 0x110
1030:2945	7409	je 0x2950
1030:2947	48	dec ax
1030:2948	745c	je 0x29a6
1030:294a	2bc0	sub ax, ax
1030:294c	e9e500	jmp 0x2a34
1030:294f	90	nop 
1030:2950	be0100	mov si, 1
1030:2953	8b7e0e	mov di, word ptr [bp + 0xe]
1030:2956	80bc2e4d00	cmp byte ptr [si + 0x4d2e], 0
1030:295b	742c	je 0x2989
1030:295d	8bde	mov bx, si
1030:295f	d1e3	shl bx, 1
1030:2961	2e8b878200	mov ax, word ptr cs:[bx + 0x82]
1030:2966	80e43f	and ah, 0x3f
1030:2969	50	push ax
1030:296a	8d46ae	lea ax, [bp - 0x52]
1030:296d	50	push ax
1030:296e	9a00009e28	lcall 0x289e, 0 ; +3: NE13 selector -> 1060
1030:2973	57	push di
1030:2974	b86400	mov ax, 0x64
1030:2977	50	push ax
1030:2978	b80104	mov ax, 0x401
1030:297b	50	push ax
1030:297c	2bc0	sub ax, ax
1030:297e	50	push ax
1030:297f	8d46ae	lea ax, [bp - 0x52]
1030:2982	16	push ss
1030:2983	50	push ax
1030:2984	9a9e290000	lcall 0, 0x299e ; +1: USER::SENDDLGITEMMESSAGE (ordinal 101)
1030:2989	46	inc si
1030:298a	83fe10	cmp si, 0x10
1030:298d	7cc7	jl 0x2956
1030:298f	57	push di
1030:2990	b83904	mov ax, 0x439
1030:2993	50	push ax
1030:2994	b80704	mov ax, 0x407
1030:2997	50	push ax
1030:2998	2bc0	sub ax, ax
1030:299a	50	push ax
1030:299b	50	push ax
1030:299c	50	push ax
1030:299d	9ae3290000	lcall 0, 0x29e3 ; +1: USER::SENDDLGITEMMESSAGE (ordinal 101)
1030:29a2	e98c00	jmp 0x2a31
1030:29a5	90	nop 
1030:29a6	8b460a	mov ax, word ptr [bp + 0xa]
1030:29a9	48	dec ax
1030:29aa	48	dec ax
1030:29ab	7411	je 0x29be
1030:29ad	2d6200	sub ax, 0x62
1030:29b0	741a	je 0x29cc
1030:29b2	2d9b00	sub ax, 0x9b
1030:29b5	741b	je 0x29d2
1030:29b7	2d1203	sub ax, 0x312
1030:29ba	744c	je 0x2a08
1030:29bc	eb8c	jmp 0x294a
1030:29be	ff760e	push word ptr [bp + 0xe]
1030:29c1	2bc0	sub ax, ax
1030:29c3	50	push ax
1030:29c4	9ad22b0000	lcall 0, 0x2bd2 ; +1: USER::ENDDIALOG (ordinal 88)
1030:29c9	eb66	jmp 0x2a31
1030:29cb	90	nop 
1030:29cc	837e0802	cmp word ptr [bp + 8], 2
1030:29d0	755f	jne 0x2a31
1030:29d2	ff760e	push word ptr [bp + 0xe]
1030:29d5	b86400	mov ax, 0x64
1030:29d8	50	push ax
1030:29d9	b80904	mov ax, 0x409
1030:29dc	50	push ax
1030:29dd	2bc0	sub ax, ax
1030:29df	50	push ax
1030:29e0	50	push ax
1030:29e1	50	push ax
1030:29e2	9a142b0000	lcall 0, 0x2b14 ; +1: USER::SENDDLGITEMMESSAGE (ordinal 101)
1030:29e7	8bf8	mov di, ax
1030:29e9	83ffff	cmp di, -1
1030:29ec	7443	je 0x2a31
1030:29ee	be0100	mov si, 1
1030:29f1	80bc2e4d00	cmp byte ptr [si + 0x4d2e], 0
1030:29f6	7407	je 0x29ff
1030:29f8	8bc7	mov ax, di
1030:29fa	4f	dec di
1030:29fb	0bc0	or ax, ax
1030:29fd	741b	je 0x2a1a
1030:29ff	46	inc si
1030:2a00	83fe10	cmp si, 0x10
1030:2a03	7cec	jl 0x29f1
1030:2a05	eb2a	jmp 0x2a31
1030:2a07	90	nop 
1030:2a08	b80100	mov ax, 1
1030:2a0b	50	push ax
1030:2a0c	b80d01	mov ax, 0x10d
1030:2a0f	99	cdq 
1030:2a10	52	push dx
1030:2a11	50	push ax
1030:2a12	9abe1dcb2b	lcall 0x2bcb, 0x1dbe ; +3: NE1 selector -> 1000
1030:2a17	eb18	jmp 0x2a31
1030:2a19	90	nop 
1030:2a1a	ff760e	push word ptr [bp + 0xe]
1030:2a1d	56	push si
1030:2a1e	b106	mov cl, 6
1030:2a20	d1e6	shl si, 1
1030:2a22	2e8a848300	mov al, byte ptr cs:[si + 0x83]
1030:2a27	2ae4	sub ah, ah
1030:2a29	d3e8	shr ax, cl
1030:2a2b	50	push ax
1030:2a2c	9aee1affff	lcall 0xffff, 0x1aee ; +3: NE18 selector -> 1088
1030:2a31	b80100	mov ax, 1
1030:2a34	5e	pop si
1030:2a35	5f	pop di
1030:2a36	4d	dec bp
1030:2a37	4d	dec bp
1030:2a38	8be5	mov sp, bp
1030:2a3a	1f	pop ds
1030:2a3b	5d	pop bp
1030:2a3c	4d	dec bp
1030:2a3d	ca0a00	retf 0xa
