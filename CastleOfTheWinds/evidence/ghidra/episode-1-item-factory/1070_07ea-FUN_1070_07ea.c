// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:07ea; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1070_258e, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

undefined2 __stdcall16far
FUN_1070_07ea(uint param_1,undefined2 param_2,uint param_3,undefined2 param_4)

{
  undefined1 *puVar1;
  int iVar2;
  int iVar3;
  undefined2 uVar4;
  
  uVar4 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  if ((param_1 & 1) == 0) {
    if ((param_1 & 0xc) != 0) {
      param_3 = 2;
    }
  }
  else {
    param_3 = 1;
  }
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1070_2a26(param_1,3,0x19a,0x2cf0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar1 = 10;
  puVar1[1] = (undefined1)param_3;
  *(uint *)(puVar1 + 8) = *(uint *)(puVar1 + 8) & 0xffbf | 0x80;
  if (param_3 == 0) {
    *(undefined2 *)(puVar1 + 4) = 0;
    *(undefined2 *)(puVar1 + 2) = 0;
    puVar1[9] = puVar1[9] | 1;
    LOCALUNLOCK(0x2cf0,param_4,uVar4);
    return param_4;
  }
  if (param_3 == 1) {
    *(undefined2 *)(puVar1 + 2) = 100;
    *(undefined2 *)(puVar1 + 4) = 0;
  }
  else if (param_3 == 2) {
    *(undefined2 *)(puVar1 + 2) = 200;
    *(undefined2 *)(puVar1 + 4) = 0;
    iVar3 = FUN_1070_258e(param_1,0xf,param_2,param_4);
    iVar3 = iVar3 * 5;
    goto LAB_1070_08b0;
  }
  iVar3 = 0;
LAB_1070_08b0:
  LOCALUNLOCK(0x2cf0,param_4,uVar4);
  iVar2 = FUN_1068_0b7c(0,0,0,3,0x38,3,param_4);
  if ((iVar2 == 0) || ((iVar3 != 0 && (iVar3 = FUN_1068_0b7c(0,0,0,iVar3,3,3,param_4), iVar3 == 0)))
     ) {
    param_4 = 0;
  }
  return param_4;
}


