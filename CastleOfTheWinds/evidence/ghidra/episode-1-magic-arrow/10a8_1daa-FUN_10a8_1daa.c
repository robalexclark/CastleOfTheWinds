// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:1daa; signature and types are provisional.
// Calls: [GDI::SELECTOBJECT, GDI::STRETCHBLT, GDI::BITBLT]
// Callers: [FUN_10a8_1602]

void __stdcall16far
FUN_10a8_1daa(undefined2 param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             undefined2 param_5,undefined2 param_6,undefined2 param_7,undefined2 param_8,
             undefined2 param_9,undefined2 param_10,undefined2 param_11,undefined2 param_12,
             undefined2 param_13,undefined2 param_14,undefined2 param_15,undefined2 param_16)

{
  int iVar1;
  undefined2 unaff_CS;
  
  iVar1 = SELECTOBJECT(unaff_CS,param_14);
  STRETCHBLT(0x2cf0,0xc6,0x88,param_9,param_10,param_11,param_12,param_16,param_5,param_6,param_7,
             param_8);
  SELECTOBJECT(0x2cf0,param_13);
  STRETCHBLT(0x2cf0,0x86,0xee,param_9,param_10,param_11,param_12,param_16,param_5,param_6,param_7,
             param_8);
  BITBLT(0x2cf0,0x20,0xcc,0,0,param_15,param_1,param_2,param_3,param_4);
  if (iVar1 != 0) {
    SELECTOBJECT(0x2cf0,iVar1);
  }
  return;
}


