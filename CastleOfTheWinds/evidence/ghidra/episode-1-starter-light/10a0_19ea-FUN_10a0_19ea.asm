10a0:19ea	1e	PUSH DS
10a0:19eb	58	POP AX
10a0:19ec	90	NOP
10a0:19ed	45	INC BP
10a0:19ee	55	PUSH BP
10a0:19ef	8bec	MOV BP,SP
10a0:19f1	1e	PUSH DS
10a0:19f2	8ed8	MOV AX,DS
10a0:19f4	83ec62	SUB SP,0x62
10a0:19f7	57	PUSH DI
10a0:19f8	56	PUSH SI
10a0:19f9	8b7606	MOV SI,word ptr [BP + 0x6]
10a0:19fc	8b5e08	MOV BX,word ptr [BP + 0x8]
10a0:19ff	895ef4	MOV word ptr [BP + -0xc],BX
10a0:1a02	8976f6	MOV word ptr [BP + -0xa],SI
10a0:1a05	c746f20000	MOV word ptr [BP + -0xe],0x0
10a0:1a0a	b106	MOV CL,0x6
10a0:1a0c	d3e3	SHL BX,CL
10a0:1a0e	03f3	ADD SI,BX
10a0:1a10	8bc6	MOV AX,SI
10a0:1a12	d1e6	SHL SI,0x1
10a0:1a14	03f0	ADD SI,AX
10a0:1a16	81c6e20c	ADD SI,0xce2
10a0:1a1a	8976fa	MOV word ptr [BP + -0x6],SI
10a0:1a1d	8bde	MOV BX,SI
10a0:1a1f	8b7ef6	MOV DI,word ptr [BP + -0xa]
10a0:1a22	eb07	JMP 0x10a0:1a2b
10a0:1a24	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1a28	750a	JNZ 0x10a0:1a34
10a0:1a2a	47	INC DI
10a0:1a2b	83c303	ADD BX,0x3
10a0:1a2e	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1a32	75f0	JNZ 0x10a0:1a24
10a0:1a34	897ef6	MOV word ptr [BP + -0xa],DI
10a0:1a37	b8a010	MOV AX,0x10a0
10a0:1a3a	8ec0	MOV AX,ES
10a0:1a3c	8b7ef4	MOV DI,word ptr [BP + -0xc]
10a0:1a3f	b106	MOV CL,0x6
10a0:1a41	8bdf	MOV BX,DI
10a0:1a43	d3e3	SHL BX,CL
10a0:1a45	035ef6	ADD BX,word ptr [BP + -0xa]
10a0:1a48	8bc3	MOV AX,BX
10a0:1a4a	d1e3	SHL BX,0x1
10a0:1a4c	03d8	ADD BX,AX
10a0:1a4e	895ea0	MOV word ptr [BP + -0x60],BX
10a0:1a51	81c3e20c	ADD BX,0xce2
10a0:1a55	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1a59	7450	JZ 0x10a0:1aab
10a0:1a5b	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1a5f	754a	JNZ 0x10a0:1aab
10a0:1a61	804f0104	OR byte ptr [BX + 0x1],0x4
10a0:1a65	8a07	MOV AL,byte ptr [BX]
10a0:1a67	2ae4	SUB AH,AH
10a0:1a69	89469e	MOV word ptr [BP + -0x62],AX
10a0:1a6c	48	DEC AX
10a0:1a6d	7509	JNZ 0x10a0:1a78
10a0:1a6f	8b07	MOV AX,word ptr [BX]
10a0:1a71	2402	AND AL,0x2
10a0:1a73	0c02	OR AL,0x2
10a0:1a75	eb25	JMP 0x10a0:1a9c
10a0:1a78	837e9e0a	CMP word ptr [BP + -0x62],0xa
10a0:1a7c	7508	JNZ 0x10a0:1a86
10a0:1a7e	8b07	MOV AX,word ptr [BX]
10a0:1a80	240b	AND AL,0xb
10a0:1a82	0c0b	OR AL,0xb
10a0:1a84	eb16	JMP 0x10a0:1a9c
10a0:1a86	8b769e	MOV SI,word ptr [BP + -0x62]
10a0:1a89	d1e6	SHL SI,0x1
10a0:1a8b	d1e6	SHL SI,0x1
10a0:1a8d	2ef6840d0180	TEST byte ptr CS:[SI + 0x10d],0x80
10a0:1a93	7409	JZ 0x10a0:1a9e
10a0:1a95	8a07	MOV AL,byte ptr [BX]
10a0:1a97	041b	ADD AL,0x1b
10a0:1a99	8a6701	MOV AH,byte ptr [BX + 0x1]
10a0:1a9c	8907	MOV word ptr [BX],AX
10a0:1a9e	804f0108	OR byte ptr [BX + 0x1],0x8
10a0:1aa2	83eb03	SUB BX,0x3
10a0:1aa5	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1aa9	75b0	JNZ 0x10a0:1a5b
10a0:1aab	8bc3	MOV AX,BX
10a0:1aad	2de20c	SUB AX,0xce2
10a0:1ab0	b90300	MOV CX,0x3
10a0:1ab3	99	CWD
10a0:1ab4	f7f9	IDIV CX
10a0:1ab6	b94000	MOV CX,0x40
10a0:1ab9	99	CWD
10a0:1aba	f7f9	IDIV CX
10a0:1abc	8956f8	MOV word ptr [BP + -0x8],DX
10a0:1abf	8b46f6	MOV AX,word ptr [BP + -0xa]
10a0:1ac2	8946fc	MOV word ptr [BP + -0x4],AX
10a0:1ac5	8b5ea0	MOV BX,word ptr [BP + -0x60]
10a0:1ac8	81c3220c	ADD BX,0xc22
10a0:1acc	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1ad0	750a	JNZ 0x10a0:1adc
10a0:1ad2	8bd0	MOV DX,AX
10a0:1ad4	8b4ef8	MOV CX,word ptr [BP + -0x8]
10a0:1ad7	8b7ef2	MOV DI,word ptr [BP + -0xe]
10a0:1ada	eb19	JMP 0x10a0:1af5
10a0:1adc	8b56fc	MOV DX,word ptr [BP + -0x4]
10a0:1adf	8b4ef8	MOV CX,word ptr [BP + -0x8]
10a0:1ae2	8b7ef2	MOV DI,word ptr [BP + -0xe]
10a0:1ae5	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1ae9	750a	JNZ 0x10a0:1af5
10a0:1aeb	42	INC DX
10a0:1aec	83c303	ADD BX,0x3
10a0:1aef	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1af3	75f0	JNZ 0x10a0:1ae5
10a0:1af5	3bd1	CMP DX,CX
10a0:1af7	7e14	JLE 0x10a0:1b0d
10a0:1af9	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1afd	7406	JZ 0x10a0:1b05
10a0:1aff	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1b03	7408	JZ 0x10a0:1b0d
10a0:1b05	83eb03	SUB BX,0x3
10a0:1b08	4a	DEC DX
10a0:1b09	3bd1	CMP DX,CX
10a0:1b0b	7fec	JG 0x10a0:1af9
10a0:1b0d	3bd1	CMP DX,CX
10a0:1b0f	7e63	JLE 0x10a0:1b74
10a0:1b11	8956fc	MOV word ptr [BP + -0x4],DX
10a0:1b14	8bf7	MOV SI,DI
10a0:1b16	d1e6	SHL SI,0x1
10a0:1b18	d1e6	SHL SI,0x1
10a0:1b1a	8b46f4	MOV AX,word ptr [BP + -0xc]
10a0:1b1d	48	DEC AX
10a0:1b1e	8942a2	MOV word ptr [BP + SI + -0x5e],AX
10a0:1b21	8b46fc	MOV AX,word ptr [BP + -0x4]
10a0:1b24	8942a4	MOV word ptr [BP + SI + -0x5c],AX
10a0:1b27	47	INC DI
10a0:1b28	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1b2c	7508	JNZ 0x10a0:1b36
10a0:1b2e	8b56fc	MOV DX,word ptr [BP + -0x4]
10a0:1b31	8b4ef8	MOV CX,word ptr [BP + -0x8]
10a0:1b34	eb19	JMP 0x10a0:1b4f
10a0:1b36	8b56fc	MOV DX,word ptr [BP + -0x4]
10a0:1b39	8b4ef8	MOV CX,word ptr [BP + -0x8]
10a0:1b3c	897ef2	MOV word ptr [BP + -0xe],DI
10a0:1b3f	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1b43	750a	JNZ 0x10a0:1b4f
10a0:1b45	4a	DEC DX
10a0:1b46	83eb03	SUB BX,0x3
10a0:1b49	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1b4d	75f0	JNZ 0x10a0:1b3f
10a0:1b4f	3bd1	CMP DX,CX
10a0:1b51	7e17	JLE 0x10a0:1b6a
10a0:1b53	897ef2	MOV word ptr [BP + -0xe],DI
10a0:1b56	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1b5a	7406	JZ 0x10a0:1b62
10a0:1b5c	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1b60	7408	JZ 0x10a0:1b6a
10a0:1b62	83eb03	SUB BX,0x3
10a0:1b65	4a	DEC DX
10a0:1b66	3bd1	CMP DX,CX
10a0:1b68	7fec	JG 0x10a0:1b56
10a0:1b6a	8956fc	MOV word ptr [BP + -0x4],DX
10a0:1b6d	3bd1	CMP DX,CX
10a0:1b6f	7fa3	JG 0x10a0:1b14
10a0:1b71	897ef2	MOV word ptr [BP + -0xe],DI
10a0:1b74	8b46f6	MOV AX,word ptr [BP + -0xa]
10a0:1b77	8946fc	MOV word ptr [BP + -0x4],AX
10a0:1b7a	8b5ea0	MOV BX,word ptr [BP + -0x60]
10a0:1b7d	81c3a20d	ADD BX,0xda2
10a0:1b81	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1b85	750b	JNZ 0x10a0:1b92
10a0:1b87	8bd0	MOV DX,AX
10a0:1b89	8b4ef8	MOV CX,word ptr [BP + -0x8]
10a0:1b8c	8b7ef2	MOV DI,word ptr [BP + -0xe]
10a0:1b8f	eb1a	JMP 0x10a0:1bab
10a0:1b92	8b56fc	MOV DX,word ptr [BP + -0x4]
10a0:1b95	8b4ef8	MOV CX,word ptr [BP + -0x8]
10a0:1b98	8b7ef2	MOV DI,word ptr [BP + -0xe]
10a0:1b9b	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1b9f	750a	JNZ 0x10a0:1bab
10a0:1ba1	42	INC DX
10a0:1ba2	83c303	ADD BX,0x3
10a0:1ba5	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1ba9	75f0	JNZ 0x10a0:1b9b
10a0:1bab	3bd1	CMP DX,CX
10a0:1bad	7e14	JLE 0x10a0:1bc3
10a0:1baf	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1bb3	7406	JZ 0x10a0:1bbb
10a0:1bb5	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1bb9	7408	JZ 0x10a0:1bc3
10a0:1bbb	83eb03	SUB BX,0x3
10a0:1bbe	4a	DEC DX
10a0:1bbf	3bd1	CMP DX,CX
10a0:1bc1	7fec	JG 0x10a0:1baf
10a0:1bc3	3bd1	CMP DX,CX
10a0:1bc5	7e5b	JLE 0x10a0:1c22
10a0:1bc7	895efa	MOV word ptr [BP + -0x6],BX
10a0:1bca	8b46f4	MOV AX,word ptr [BP + -0xc]
10a0:1bcd	40	INC AX
10a0:1bce	8bf7	MOV SI,DI
10a0:1bd0	d1e6	SHL SI,0x1
10a0:1bd2	d1e6	SHL SI,0x1
10a0:1bd4	8942a2	MOV word ptr [BP + SI + -0x5e],AX
10a0:1bd7	8952a4	MOV word ptr [BP + SI + -0x5c],DX
10a0:1bda	47	INC DI
10a0:1bdb	8b5efa	MOV BX,word ptr [BP + -0x6]
10a0:1bde	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1be2	7506	JNZ 0x10a0:1bea
10a0:1be4	8b4ef8	MOV CX,word ptr [BP + -0x8]
10a0:1be7	eb17	JMP 0x10a0:1c00
10a0:1bea	8b4ef8	MOV CX,word ptr [BP + -0x8]
10a0:1bed	897ef2	MOV word ptr [BP + -0xe],DI
10a0:1bf0	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1bf4	750a	JNZ 0x10a0:1c00
10a0:1bf6	4a	DEC DX
10a0:1bf7	83eb03	SUB BX,0x3
10a0:1bfa	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1bfe	75f0	JNZ 0x10a0:1bf0
10a0:1c00	3bd1	CMP DX,CX
10a0:1c02	7e17	JLE 0x10a0:1c1b
10a0:1c04	897ef2	MOV word ptr [BP + -0xe],DI
10a0:1c07	f6470120	TEST byte ptr [BX + 0x1],0x20
10a0:1c0b	7406	JZ 0x10a0:1c13
10a0:1c0d	f6470104	TEST byte ptr [BX + 0x1],0x4
10a0:1c11	7408	JZ 0x10a0:1c1b
10a0:1c13	83eb03	SUB BX,0x3
10a0:1c16	4a	DEC DX
10a0:1c17	3bd1	CMP DX,CX
10a0:1c19	7fec	JG 0x10a0:1c07
10a0:1c1b	895efa	MOV word ptr [BP + -0x6],BX
10a0:1c1e	3bd1	CMP DX,CX
10a0:1c20	7fa8	JG 0x10a0:1bca
10a0:1c22	8bc7	MOV AX,DI
10a0:1c24	4f	DEC DI
10a0:1c25	0bc0	OR AX,AX
10a0:1c27	7419	JZ 0x10a0:1c42
10a0:1c29	8bf7	MOV SI,DI
10a0:1c2b	d1e6	SHL SI,0x1
10a0:1c2d	d1e6	SHL SI,0x1
10a0:1c2f	8b52a2	MOV DX,word ptr [BP + SI + -0x5e]
10a0:1c32	8b42a4	MOV AX,word ptr [BP + SI + -0x5c]
10a0:1c35	8946f6	MOV word ptr [BP + -0xa],AX
10a0:1c38	897ef2	MOV word ptr [BP + -0xe],DI
10a0:1c3b	8956f4	MOV word ptr [BP + -0xc],DX
10a0:1c3e	e9fbfd	JMP 0x10a0:1a3c
10a0:1c42	5e	POP SI
10a0:1c43	5f	POP DI
10a0:1c44	4d	DEC BP
10a0:1c45	4d	DEC BP
10a0:1c46	8be5	MOV SP,BP
10a0:1c48	1f	POP DS
10a0:1c49	5d	POP BP
10a0:1c4a	4d	DEC BP
10a0:1c4b	ca0400	RETF 0x4
