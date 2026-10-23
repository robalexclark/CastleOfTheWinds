// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:1daa; signature and types are provisional.
// Calls: [GDI::STRETCHBLT, GDI::SELECTOBJECT, GDI::BITBLT]
// Callers: [FUN_1078_4c26, FUN_1090_1602]

void __stdcall16far
FUN_1090_1daa(undefined2 param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             undefined2 param_5,undefined2 param_6,undefined2 param_7,undefined2 param_8,
             undefined2 param_9,undefined2 param_10,undefined2 param_11,undefined2 param_12,
             undefined2 param_13,undefined2 param_14,undefined2 param_15,undefined2 param_16)

{
  int iVar1;
  undefined2 unaff_CS;
  
  iVar1 = SELECTOBJECT(unaff_CS,param_14);
  STRETCHBLT(0x32f0,0xc6,0x88,param_9,param_10,param_11,param_12,param_16,param_5,param_6,param_7,
             param_8);
  SELECTOBJECT(0x32f0,param_13);
  STRETCHBLT(0x32f0,0x86,0xee,param_9,param_10,param_11,param_12,param_16,param_5,param_6,param_7,
             param_8);
  BITBLT(0x32f0,0x20,0xcc,0,0,param_15,param_1,param_2,param_3,param_4);
  if (iVar1 != 0) {
    SELECTOBJECT(0x32f0,iVar1);
  }
  return;
}


