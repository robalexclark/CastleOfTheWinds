10b0:2d60	1e	PUSH DS
10b0:2d61	58	POP AX
10b0:2d62	90	NOP
10b0:2d63	45	INC BP
10b0:2d64	55	PUSH BP
10b0:2d65	8bec	MOV BP,SP
10b0:2d67	1e	PUSH DS
10b0:2d68	8ed8	MOV AX,DS
10b0:2d6a	83ec08	SUB SP,0x8
10b0:2d6d	57	PUSH DI
10b0:2d6e	56	PUSH SI
10b0:2d6f	8b7606	MOV SI,word ptr [BP + 0x6]
10b0:2d72	8b7e0c	MOV DI,word ptr [BP + 0xc]
10b0:2d75	a1c80c	MOV AX,[0xcc8]
10b0:2d78	2b06c60c	SUB AX,word ptr [0xcc6]
10b0:2d7c	3bc6	CMP AX,SI
10b0:2d7e	7351	JNC 0x10b0:2dd1
10b0:2d80	ff36ca0c	PUSH word ptr [0xcca]
10b0:2d84	9a3000f02c	CALLF 0x2cf0:0030
10b0:2d89	ff36ca0c	PUSH word ptr [0xcca]
10b0:2d8d	8bc6	MOV AX,SI
10b0:2d8f	2d0004	SUB AX,0x400
10b0:2d92	1bc9	SBB CX,CX
10b0:2d94	f7d1	NOT CX
10b0:2d96	23c1	AND AX,CX
10b0:2d98	80c404	ADD AH,0x4
10b0:2d9b	8bc8	MOV CX,AX
10b0:2d9d	0306c80c	ADD AX,word ptr [0xcc8]
10b0:2da1	2bd2	SUB DX,DX
10b0:2da3	52	PUSH DX
10b0:2da4	50	PUSH AX
10b0:2da5	b84200	MOV AX,0x42
10b0:2da8	50	PUSH AX
10b0:2da9	8bf9	MOV DI,CX
10b0:2dab	9a2400f02c	CALLF 0x2cf0:0024
10b0:2db0	a3ca0c	MOV [0xcca],AX
10b0:2db3	8bc7	MOV AX,DI
10b0:2db5	ff36ca0c	PUSH word ptr [0xcca]
10b0:2db9	8946fc	MOV word ptr [BP + -0x4],AX
10b0:2dbc	9a2c00f02c	CALLF 0x2cf0:002c
10b0:2dc1	8bf8	MOV DI,AX
10b0:2dc3	89560e	MOV word ptr [BP + 0xe],DX
10b0:2dc6	033ec60c	ADD DI,word ptr [0xcc6]
10b0:2dca	8b46fc	MOV AX,word ptr [BP + -0x4]
10b0:2dcd	0106c80c	ADD word ptr [0xcc8],AX
10b0:2dd1	56	PUSH SI
10b0:2dd2	ff760a	PUSH word ptr [BP + 0xa]
10b0:2dd5	ff7608	PUSH word ptr [BP + 0x8]
10b0:2dd8	8b460e	MOV AX,word ptr [BP + 0xe]
10b0:2ddb	50	PUSH AX
10b0:2ddc	57	PUSH DI
10b0:2ddd	897ef8	MOV word ptr [BP + -0x8],DI
10b0:2de0	8946fa	MOV word ptr [BP + -0x6],AX
10b0:2de3	9a820c1010	CALLF 0x1010:0c82
10b0:2de8	83c40a	ADD SP,0xa
10b0:2deb	0136c60c	ADD word ptr [0xcc6],SI
10b0:2def	8b46f8	MOV AX,word ptr [BP + -0x8]
10b0:2df2	8b56fa	MOV DX,word ptr [BP + -0x6]
10b0:2df5	03c6	ADD AX,SI
10b0:2df7	5e	POP SI
10b0:2df8	5f	POP DI
10b0:2df9	4d	DEC BP
10b0:2dfa	4d	DEC BP
10b0:2dfb	8be5	MOV SP,BP
10b0:2dfd	1f	POP DS
10b0:2dfe	5d	POP BP
10b0:2dff	4d	DEC BP
10b0:2e00	ca0a00	RETF 0xa
