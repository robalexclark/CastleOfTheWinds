// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:0000; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

int * __stdcall16far FUN_1070_0000(uint param_1,uint param_2,uint param_3,int *param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  uint uVar3;
  int iVar4;
  undefined2 uVar5;
  int *piVar6;
  undefined2 local_6;
  
  piVar6 = param_4;
                    /* Segment:    15
                       Offset:     00028170
                       Length:     2d25
                       Min Alloc:  2d26
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_1 & 2) != 0) {
    param_2 = (param_2 - 4 & ~-(uint)(param_2 < 4)) + 4;
  }
  if (param_3 != 0) goto LAB_1070_0045;
  if ((param_1 & 0x40) != 0) goto LAB_1070_0045;
  while( true ) {
    param_3 = FUN_1070_2a26(param_1,0xb,0x201,0x2cf0,param_2);
    param_3 = param_3 & 0xff;
LAB_1070_0045:
    if ((param_1 & 1) != 0) break;
    if (((param_1 & 2) == 0) || (1 < param_3)) goto LAB_1070_004d;
  }
  param_3 = 0;
LAB_1070_004d:
  *puVar2 = 5;
  puVar2[1] = (undefined1)param_3;
  iVar4 = param_3 * 8;
  uVar5 = 0x1070;
  uVar1 = *(undefined2 *)(iVar4 + 0x23e);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar4 + 0x23c);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  if (puVar2[1] == '\0') {
    LOCALUNLOCK(0x1070,param_4,piVar6);
    return param_4;
  }
  if ((param_3 == 1) || ((param_1 & 8) != 0)) {
LAB_1070_00e0:
    *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xfdff | 0x400;
    local_6 = 0xffff;
    *(undefined2 *)(puVar2 + 4) = 0;
    *(undefined2 *)(puVar2 + 2) = 0;
  }
  else {
    if ((param_1 & 3) == 0) {
      uVar5 = 0x1058;
      uVar3 = FUN_1058_0314(100);
      if (uVar3 < 0x37) goto LAB_1070_00e0;
    }
    *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xfbff | 0x200;
    local_6 = 1;
  }
  LOCALUNLOCK(uVar5,param_4,piVar6);
  if ((*(int *)(iVar4 + 0x238) == 0) ||
     (iVar4 = FUN_1068_0b7c(0,0,0,local_6,*(int *)(iVar4 + 0x238),*(undefined2 *)(iVar4 + 0x23a),
                            param_4), iVar4 != 0)) {
    if (param_3 != 10) {
      return param_4;
    }
    *(byte *)(*param_4 + 9) = *(byte *)(*param_4 + 9) | 1;
    iVar4 = FUN_1068_0b7c(0,0,0,1,0x28,3,param_4);
    if (iVar4 != 0) {
      return param_4;
    }
  }
  return (int *)0x0;
}


